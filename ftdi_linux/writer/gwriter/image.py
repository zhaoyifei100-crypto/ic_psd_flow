"""Firmware image preparation and the original CRC-32 variant."""

from __future__ import annotations

from dataclasses import dataclass

from .errors import UsageError


# The table in Main.xcrc32() is the MSB-first 0x04C11DB7 table.  Its update is
# crc = (crc << 8) ^ table[(crc >> 24) ^ byte], init=0xFFFFFFFF, xorout=0.
# (This is CRC-32/MPEG-2's polynomial/bit order, despite the comment in the
# reverse-engineering report calling it reflected.)
def _make_crc_table():
    table = []
    for i in range(256):
        value = i << 24
        for _ in range(8):
            if value & 0x80000000:
                value = ((value << 1) ^ 0x04C11DB7) & 0xFFFFFFFF
            else:
                value = (value << 1) & 0xFFFFFFFF
        table.append(value)
    return table


_CRC_TABLE = _make_crc_table()


def xcrc32(data, length=None):
    """Exact equivalent of Main.xcrc32(data, length)."""

    if length is None:
        length = len(data)
    crc = 0xFFFFFFFF
    for i in range(int(length)):
        crc = ((crc << 8) & 0xFFFFFFFF) ^ _CRC_TABLE[((crc >> 24) ^ data[i]) & 0xFF]
    return crc & 0xFFFFFFFF


def iter_page_chunks(offset, length, page_size, max_chunk=2048):
    """Yield flash-write chunks never crossing a NOR page boundary."""

    offset = int(offset)
    length = int(length)
    page_size = int(page_size)
    max_chunk = int(max_chunk)
    pos = offset
    end = offset + length
    while pos < end:
        if pos % page_size == 0:
            span = min(end - pos, max_chunk)
        else:
            span = min(end - pos, page_size - (pos % page_size), max_chunk)
        if span <= 0:
            raise UsageError("invalid flash program chunking")
        yield pos, span
        pos += span


@dataclass
class PreparedImage:
    buffer: bytearray
    offset: int
    program_size: int
    program_shift: int
    original_size: int
    truncated: bool
    tag_offset: int = -1
    tag_payload: bytes = b""
    crc32: int = 0


def _find_svid_tag(buf, program_size, capacity):
    prefix = b"\xAA\xAA\xAA\xAA"
    suffix = b"\x55\x55\x55\x55"
    start = 0
    while True:
        idx = buf.find(prefix, start, program_size)
        if idx < 0:
            return -1
        if idx + 14 <= capacity and buf[idx + 10 : idx + 14] == suffix:
            return idx
        start = idx + 1


def prepare_image(raw, capacity, offset=0, allow_header_shift=True):
    """Apply the original SVID-header shift and return a full flash buffer.

    The Windows tool prepends 4096 bytes of 0xFF when it detects the SVID tag
    with bytes 4/5 equal to 0x22/0x02 and the image is smaller than 512 KiB.
    All other bytes are initialized to 0xFF, as in mcu_init_program_buff().
    """

    raw = bytes(raw)
    offset = int(offset)
    capacity = int(capacity)
    if offset < 0 or offset > capacity:
        raise UsageError(
            "offset 0x{:x} is outside flash capacity 0x{:x}".format(offset, capacity)
        )
    max_len = capacity - offset
    program_size = min(len(raw), max_len)
    truncated = len(raw) > max_len
    buf = bytearray(b"\xFF") * capacity
    buf[offset : offset + program_size] = raw[:program_size]
    tag_offset = _find_svid_tag(buf, program_size, capacity)
    tag_payload = bytes(buf[tag_offset + 4 : tag_offset + 10]) if tag_offset >= 0 else b""
    shift = 0
    if (
        allow_header_shift
        and offset == 0
        and tag_offset >= 0
        and buf[tag_offset + 4] == 0x22
        and buf[tag_offset + 5] == 0x02
        and program_size + 4096 <= capacity
    ):
        shifted = bytearray(b"\xFF") * capacity
        shifted[4096 : 4096 + program_size] = buf[:program_size]
        buf = shifted
        program_size += 4096
        shift = 4096
        tag_offset += 4096
    crc = xcrc32(buf[offset : offset + program_size])
    return PreparedImage(
        buffer=buf,
        offset=offset,
        program_size=program_size,
        program_shift=shift,
        original_size=len(raw),
        truncated=truncated,
        tag_offset=tag_offset,
        tag_payload=tag_payload,
        crc32=crc,
    )
