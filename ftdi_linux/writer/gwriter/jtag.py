"""FTDI MPSSE byte-queue builder and the original two-wire GSE1001 timing.

This is a direct port of writer/decompiled/G-Writer/jtag.cs.  In particular the
target debug port is *not* a standard four-wire JTAG port: AD0 is TCK and AD1
is a bidirectional TMSC line.  The byte-for-byte command construction below is
therefore kept intentionally close to the original implementation.
"""

from __future__ import annotations

import logging
import time

from .errors import HardwareError, ProtocolError, UsageError
from .d2xx import (
    FT_BITMODE_MPSSE,
    FT_BITMODE_RESET,
    FT_DEVICE_2232C,
    FT_DEVICE_2232H,
    FT_DEVICE_232H,
    FT_DEVICE_4232H,
    FT_PURGE_RX,
)


log = logging.getLogger(__name__)

MAX_QUEUE_BYTES = 65535

# TAP state encoding from jtag.cs
TAP_DREXIT2 = 0
TAP_DREXIT1 = 1
TAP_DRSHIFT = 2
TAP_DRPAUSE = 3
TAP_IRSELECT = 4
TAP_DRUPDATE = 5
TAP_DRCAPTURE = 6
TAP_DRSELECT = 7
TAP_IREXIT2 = 8
TAP_IREXIT1 = 9
TAP_IRSHIFT = 10
TAP_IRPAUSE = 11
TAP_IDLE = 12
TAP_IRUPDATE = 13
TAP_IRCAPTURE = 14
TAP_RESET = 15

SCAN_IN = 1
SCAN_OUT = 2
SCAN_IO = 3

_SET_DATA_BITS_LOW = 0x80
_SET_DATA_BITS_HIGH = 0x82
_SET_CLOCK = 0x86
_SEND_IMMEDIATE = 0x87
_ENABLE_3PHASE = 0x8C
_DISABLE_CLOCK_DIVIDE = 0x8A
_DISABLE_ADAPTIVE_CLOCK = 0x97
_TURN_ON_LOOPBACK = 0x84
_TURN_OFF_LOOPBACK = 0x85

_DIR_TCK_OUT_TMS_IN = 0x51
_DIR_TCK_OUT_TMS_OUT = 0x53
_DIR_INIT = 0xFB

_CLOCK_BASE_HZ = 6_000_000

# seq_N arrays in jtag.cs.  Index zero is the bit count; the remaining values
# are the TMS levels used by tap_state_change_from_*.
_SEQS = {
    1: [7, 1, 1, 1, 1, 1, 1, 1],
    2: [7, 0, 0, 0, 0, 0, 0, 0],
    3: [3, 1, 1, 0],
    4: [7, 1, 1, 1, 0, 1, 0, 0],
    5: [3, 1, 0, 0],
    6: [5, 1, 1, 1, 0, 0],
    7: [2, 1, 0],
    8: [7, 0, 1, 0, 1, 0, 0, 0],
    9: [4, 1, 0, 1, 0],
    10: [1, 0],
    11: [6, 1, 1, 1, 0, 1, 0],
    12: [7, 1, 1, 0, 1, 1, 0, 0],
    13: [4, 1, 1, 0, 0],
    14: [6, 1, 1, 1, 1, 0, 0],
    15: [7, 0, 1, 1, 0, 1, 0, 0],
    16: [5, 1, 1, 0, 1, 0],
    17: [7, 1, 1, 1, 1, 0, 1, 0],
}

# source state -> target state -> seq_N (default seq_1)
_TRANSITIONS = {
    TAP_IRPAUSE: {2: 6, 3: 11, 10: 7, 11: 10, 12: 3},
    TAP_IRSHIFT: {2: 6, 3: 11, 10: 14, 11: 7, 12: 3},
    TAP_DRSHIFT: {2: 6, 3: 7, 10: 14, 11: 17, 12: 3},
    TAP_DRPAUSE: {2: 7, 3: 10, 10: 14, 11: 17, 12: 3},
    TAP_IDLE: {2: 5, 3: 9, 10: 13, 11: 16, 12: 2},
    TAP_RESET: {2: 4, 3: 8, 10: 12, 11: 15, 12: 2},
}

_RESET_SEQ = [
    0, 0, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1,
    1, 0, 0, 0, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 0,
    0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 1, 1, 0, 1, 1, 1, 0, 0,
    1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 1, 1, 0, 0, 1, 0,
    0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0xAA, 0xAA,
]


class JtagEngine:
    def __init__(
        self, handle, device_info, clock_hz=1_000_000, swap=False, gpio_read=None
    ):
        self.handle = handle
        self.device_info = device_info
        self.clock_hz = int(clock_hz)
        if self.clock_hz < 92 or self.clock_hz > _CLOCK_BASE_HZ:
            raise UsageError(
                "clock must be between 92 and {} Hz (the original MPSSE "
                "divider uses a 6 MHz base and a 16-bit divisor)".format(
                    _CLOCK_BASE_HZ
                )
            )
        device_type = int(getattr(device_info, "type", FT_DEVICE_4232H))
        # The original called FT2232C/D current_device=0 and FT4232H
        # current_device=1.  The H/X-family parts use the same fast clock
        # divider in this port.
        self.legacy_2232c = device_type == FT_DEVICE_2232C
        self.current_device = 0 if self.legacy_2232c else 1
        self.batch_size = 12 if self.legacy_2232c else 24
        # swap=False: TCK=AD0, TMSC/read=AD1/AD2 (original wiring).
        # swap=True:  TCK=AD1, TMSC=AD0; reads use GET_DATA_BITS_LOW (0x81)
        # because MPSSE's 0x22 input opcode always clocks AD0.
        self.swap = bool(swap)
        self.gpio_read = self.swap if gpio_read is None else bool(gpio_read)

        self.out_buffer = bytearray()
        self.rx_buffer = b""
        self.push_idx = 0
        self.pop_idx = 0
        self.cur_tap_state = TAP_RESET
        self.target_tap_state = TAP_RESET
        self.return_tap_state = TAP_IDLE

    def set_swap(self, swap, gpio_read=None):
        """Select normal or swapped JTAG pins without reopening the FTDI."""

        self.swap = bool(swap)
        self.gpio_read = self.swap if gpio_read is None else bool(gpio_read)

    # ------------------------------------------------------------------ raw IO
    def _drain_input(self):
        self.handle.drain_rx()

    def _write_raw(self, data):
        self.handle.write_all(bytes(data))

    def _read_exact(self, count, timeout_ms=1000):
        return self.handle.read_exact(int(count), timeout_ms=timeout_ms)

    def initialize(self):
        """Reset, enter MPSSE, loopback-sync, configure clock and GPIO."""

        h = self.handle
        h.reset()
        h.purge(FT_PURGE_RX)
        h.set_usb_parameters(65535, 65535)
        h.set_chars(0, 0, 0, 0)
        h.set_timeouts(500, 500)
        h.set_latency(2 if self.legacy_2232c else 1)
        h.set_bitmode(0, FT_BITMODE_RESET)
        h.set_bitmode(0, FT_BITMODE_MPSSE)
        time.sleep(0.05)
        # Enable MPSSE loopback for the handshake, exactly as the original.
        self._write_raw(b"\x84")
        self.sync_mpsse()
        time.sleep(0.05)
        self.set_clock(self.clock_hz)
        time.sleep(0.02)
        self._write_raw(b"\x85")  # turn loopback off
        self._drain_input()
        self.set_gpio_low(19, 19)
        # InitGPIO(): direction=0xFB.  Mirror bits 0/1 for swapped pins so
        # logical TCK idles high and TMS idles low in either mapping.
        init_value = 0x8A if self.swap else 0x89
        self._write_raw(bytes([_SET_DATA_BITS_LOW, init_value, _DIR_INIT]))
        # Three-phase clocking is part of the original 2-wire timing.
        self._write_raw(bytes([_ENABLE_3PHASE]))

    def sync_mpsse(self):
        """Bad-command handshake; passes only when 0xFA echo is observed."""

        self._drain_input()
        self._write_raw(b"\xAA")
        response = self._read_exact(2, 1000)
        if response != b"\xFA\xAA":
            raise ProtocolError(
                "MPSSE synchronisation failed: expected FA AA, got {}".format(
                    response.hex().upper()
                )
            )
        self._write_raw(b"\xAB")
        response = self._read_exact(2, 1000)
        if response != b"\xFA\xAB":
            raise ProtocolError(
                "MPSSE synchronisation failed: expected FA AB, got {}".format(
                    response.hex().upper()
                )
            )
        # A bad command is rejected immediately; there should normally be no
        # trailing bytes. Drain any inter-command noise without failing.
        self._drain_input()

    def set_clock(self, clock):
        clock = int(clock)
        if self.legacy_2232c:
            # Original code hardcodes divisor 12 for FT2232D/C.
            value = 12
        else:
            value = (_CLOCK_BASE_HZ // clock) - 1
            if value < 0 or value > 0xFFFF:
                raise UsageError(
                    "clock {} Hz is outside the MPSSE range".format(clock)
                )
        self._write_raw(bytes([_SET_CLOCK, value & 0xFF, (value >> 8) & 0xFF]))
        self._effective_clock_hz = (
            _CLOCK_BASE_HZ / (value + 1) if not self.legacy_2232c else None
        )

    def set_gpio_low(self, value, direction):
        self._write_raw(bytes([_SET_DATA_BITS_LOW, value & 0xFF, direction & 0xFF]))

    def read_gpio(self):
        # Original ReadGPIO(): GET high byte + SEND_IMMEDIATE; the returned
        # sample byte is then read with a one-byte GetQueueStatus/Read.
        self._write_raw(b"\x83\x87")
        return self._read_exact(1, 500)[0]

    def _emit(self, data):
        self.out_buffer.extend(data)
        self.push_idx += len(data)
        if len(self.out_buffer) > MAX_QUEUE_BYTES:
            raise ProtocolError(
                "MPSSE queue overflow ({} > {} bytes)".format(
                    len(self.out_buffer), MAX_QUEUE_BYTES
                )
            )

    # ----------------------------------------------------------- 2-wire bits
    def tck_tms_out(self, tck, tms):
        if self.swap:
            # Logical TCK is AD1 and logical TMSC is AD0.
            value = (2 if tck == 1 else 0) | (1 if tms == 1 else 0)
        else:
            value = (1 if tck == 1 else 0) | (2 if tms == 1 else 0)
        self._emit(bytes([_SET_DATA_BITS_LOW, value, _DIR_TCK_OUT_TMS_OUT]))
        if self.legacy_2232c and tms == 1:
            # Kept for byte-level compatibility with the original.
            self._emit(bytes([_SET_DATA_BITS_LOW, value, _DIR_TCK_OUT_TMS_OUT]))

    def tck_tms_in(self):
        if not self.gpio_read:
            self._emit(
                bytes(
                    [
                        _SET_DATA_BITS_LOW,
                        0,
                        _DIR_TCK_OUT_TMS_IN,
                        0x22,
                        0x00,
                    ]
                )
            )
            self.pop_idx += 1
            return
        # In swapped mode MPSSE's fixed clock (AD0) is TMSC, not TCK, so
        # 0x22 cannot be used.  Sample the bidirectional GPIO pin while TCK
        # is low, then pulse TCK on the selected pin, matching 0x22's
        # "sample just before the rising edge" timing.
        if self.swap:
            tck_mask = 0x02  # TCK=AD1, TMSC input=AD0
            direction = 0x52  # bit1 out, bit0 in, plus original bits4/6
        else:
            tck_mask = 0x01  # internal test mode: normal wires, GPIO sample AD1
            direction = 0x51  # bit0 out, bit1 in, plus original bits4/6
        self._emit(bytes([_SET_DATA_BITS_LOW, 0, direction]))
        self._emit(bytes([0x81]))  # GET_DATA_BITS_LOW while TCK is low
        self._emit(bytes([_SET_DATA_BITS_LOW, tck_mask, direction]))
        self._emit(bytes([_SET_DATA_BITS_LOW, 0, direction]))
        self._emit(bytes([_SEND_IMMEDIATE]))
        self.pop_idx += 1

    def tck_tms_in_ignore(self, tck):
        if self.gpio_read:
            if self.swap:
                value = 2 if tck == 1 else 0
                direction = 0x52
            else:
                value = 1 if tck == 1 else 0
                direction = 0x51
        else:
            value = 1 if tck == 1 else 0
            direction = _DIR_TCK_OUT_TMS_IN
        self._emit(bytes([_SET_DATA_BITS_LOW, value, direction]))

    # --------------------------------------------------------------- TAP state
    def tap_state_change(self, skip):
        src = self.cur_tap_state
        if src not in _TRANSITIONS:
            return False
        table = _TRANSITIONS[src]
        seq = _SEQS[table.get(self.target_tap_state, 1)]
        count = seq[0]
        bits = seq[1 : 1 + count]
        for bit in bits[skip:]:
            self.tck_tms_out(0, 1)
            self.tck_tms_out(1, 1)
            self.tck_tms_out(0, bit)
            self.tck_tms_out(1, bit)
            self.tck_tms_in_ignore(0)
            self.tck_tms_in_ignore(1)
        return True

    def jtag_reset(self):
        # Drop any pending queue, then clock 10 zero-TMS cycles and the
        # original state-recovery bit sequence.
        self.out_buffer.clear()
        self.push_idx = 0
        self.pop_idx = 0
        self.rx_buffer = b""
        for _ in range(10):
            self.tck_tms_out(0, 0)
        j = 0
        while _RESET_SEQ[j] != 0xAA:
            self.tck_tms_out(_RESET_SEQ[j], _RESET_SEQ[j + 1])
            j += 2
        self.jtag_execute_queue()
        self.cur_tap_state = TAP_RESET
        self.target_tap_state = TAP_RESET

    def jtag_idle(self, cycle):
        if self.cur_tap_state != TAP_IDLE:
            self.target_tap_state = TAP_IDLE
            self.tap_state_change(0)
            self.cur_tap_state = self.target_tap_state
        for _ in range(int(cycle)):
            self.tck_tms_out(0, 1)
            self.tck_tms_out(1, 1)
            self.tck_tms_out(0, 0)
            self.tck_tms_out(1, 0)
            self.tck_tms_in_ignore(0)
            self.tck_tms_in_ignore(1)
        if self.cur_tap_state != self.return_tap_state:
            self.target_tap_state = self.return_tap_state
            self.tap_state_change(0)
            self.cur_tap_state = self.target_tap_state

    def jtag_scan(self, ir_scan, scan_type, out_buf, size):
        wanted = TAP_IRSHIFT if ir_scan else TAP_DRSHIFT
        if self.cur_tap_state != wanted:
            self.target_tap_state = wanted
            self.tap_state_change(0)
            self.cur_tap_state = self.target_tap_state
        out_buf = bytes(out_buf)
        size = int(size)
        for i in range(size):
            tms = 1 if i == size - 1 else 0
            tdi = 1
            mask = 1 << (i & 7)
            byte_idx = i // 8
            if (
                scan_type != SCAN_IN
                and byte_idx < len(out_buf)
                and (out_buf[byte_idx] & mask) == mask
            ):
                tdi = 0
            self.tck_tms_out(0, tdi)
            self.tck_tms_out(1, tdi)
            self.tck_tms_out(0, tms)
            self.tck_tms_out(1, tms)
            if scan_type != SCAN_OUT:
                self.tck_tms_in()
            else:
                self.tck_tms_in_ignore(0)
                self.tck_tms_in_ignore(1)
        if self.cur_tap_state != self.return_tap_state:
            self.target_tap_state = self.return_tap_state
            self.tap_state_change(1)
            self.cur_tap_state = self.target_tap_state

    def queue_ir(self, value, num_bits=5):
        count = (int(num_bits) + 7) // 8
        self.jtag_scan(
            True,
            SCAN_OUT,
            int(value).to_bytes(count, "little"),
            int(num_bits),
        )

    def queue_dr(self, value, num_bits, scan_type=SCAN_IO):
        count = (int(num_bits) + 7) // 8
        self.jtag_scan(
            False,
            int(scan_type),
            int(value).to_bytes(count, "little"),
            int(num_bits),
        )

    def jtag_execute_queue(self):
        """Send the queued bytes and return one LSB sample per input bit."""

        if self.pop_idx < 0 or len(self.out_buffer) == 0:
            self.out_buffer.clear()
            self.push_idx = 0
            self.pop_idx = 0
            self.rx_buffer = b""
            return []
        self._drain_input()
        payload = bytes(self.out_buffer)
        if self.legacy_2232c:
            payload += bytes([_SEND_IMMEDIATE])
        self._write_raw(payload)
        expected = self.pop_idx
        rx = self._read_exact(expected, timeout_ms=1500) if expected else b""
        self.rx_buffer = rx
        if self.gpio_read:
            sample_mask = 0x01 if self.swap else 0x02
        else:
            sample_mask = 0x01
        samples = [1 if (b & sample_mask) else 0 for b in rx]
        self.out_buffer.clear()
        self.push_idx = 0
        self.pop_idx = 0
        return samples

    # ------------------------------------------------------- high-level scans
    def read_idcode(self):
        self.return_tap_state = TAP_IDLE
        self.queue_ir(0x01, 5)
        self.queue_dr(0, 32, SCAN_IN)
        bits = self.jtag_execute_queue()
        return _pack_bits(bits)

    def read_dtmcs(self):
        self.return_tap_state = TAP_IDLE
        self.queue_ir(0x10, 5)
        self.queue_dr(0, 32, SCAN_IN)
        bits = self.jtag_execute_queue()
        return _pack_bits(bits)

    def read_dmi(self):
        # Kept as a diagnostic method matching jtag.cs (not the normal DMI
        # transaction path, which is implemented in riscv.py).
        self.return_tap_state = TAP_IDLE
        self.queue_ir(0x11, 5)
        self.queue_dr(0, 41, SCAN_IN)
        bits = self.jtag_execute_queue()
        value = 0
        for i, bit in enumerate(bits):
            if bit:
                value |= 1 << (i & 31)
        return value


def _pack_bits(bits):
    value = 0
    for i, bit in enumerate(bits):
        if bit:
            value |= 1 << i
    return value
