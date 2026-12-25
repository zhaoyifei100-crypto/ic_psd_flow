"""D2XX device discovery and deterministic channel selection."""

from __future__ import annotations

from .errors import DeviceBusyError, DeviceNotFoundError, UsageError


_CHANNEL_INDEX = {"a": 0, "b": 1}


def _port_groups(devices):
    """Group D2XX nodes that belong to the same physical multi-port device.

    Some D2XX builds report one node per interface with the same serial, while
    others append A/B/C/D.  Both forms are accepted.  When the serial is
    duplicated, device-list order is the channel order (A first).
    """

    groups = {}
    for dev in devices:
        serial = dev.serial
        key = serial
        if len(serial) > 2 and serial[-1] in "ABCD":
            base = serial[:-1]
            # Only strip a port suffix when another listed interface shares the
            # same prefix.  A genuine single-device serial ending in A is left
            # untouched.
            if any(
                other.serial != serial and other.serial.startswith(base)
                for other in devices
            ):
                key = base
        groups.setdefault(key, []).append(dev)
    return groups


def _pick_channel(candidates, channel):
    if channel not in _CHANNEL_INDEX:
        raise UsageError("channel must be 'a' or 'b'")
    if not candidates:
        raise DeviceNotFoundError("no matching FTDI interface")
    # D2XX on Linux appends A/B to the serial for multi-port parts and also
    # gives each interface its own LocId (e.g. AD8B2NFNA / AD8B2NFNB with
    # LocId ...1071 / ...1072).  Prefer that explicit channel identity over
    # list order / LocId grouping.
    letters = {}
    for dev in candidates:
        if dev.serial and dev.serial[-1:].upper() in ("A", "B"):
            letters.setdefault(dev.serial[-1].upper(), []).append(dev)
    wanted = channel.upper()
    if len(letters) >= 2 and all(len(group) == 1 for group in letters.values()):
        if wanted not in letters:
            raise DeviceNotFoundError(
                "FTDI device has no channel {} (available: {})".format(
                    wanted, ", ".join(sorted(letters))
                )
            )
        return letters[wanted][0]
    if len(letters) >= 2:
        raise UsageError(
            "multiple interfaces share the same port suffix; refusing to guess "
            "from device-list order. Use --index N explicitly."
        )
    loc_ids = {dev.loc_id for dev in candidates}
    if len(loc_ids) > 1:
        raise UsageError(
            "multiple physical FTDI devices share this serial (or have blank "
            "serials); refusing to guess a channel from device-list order. "
            "Use --index N explicitly."
        )
    idx = _CHANNEL_INDEX[channel]
    if idx >= len(candidates):
        raise DeviceNotFoundError(
            "FTDI device has only {} interface(s); channel {} is not available".format(
                len(candidates), wanted
            )
        )
    return candidates[idx]


def select_device(devices, serial=None, channel="a", index=None):
    """Resolve --index / --serial / --channel into one DeviceInfo."""

    if not devices:
        raise DeviceNotFoundError(
            "no FTDI D2XX devices found. Check USB connection and whether "
            "ftdi_sio is holding the device (see docs/LINUX_USAGE.md)."
        )
    if index is not None:
        if index < 0 or index >= len(devices):
            raise DeviceNotFoundError(
                "device index {} out of range (0..{})".format(index, len(devices) - 1)
            )
        return devices[index]

    groups = _port_groups(devices)
    if serial is None:
        if len(groups) != 1:
            details = ", ".join(
                "{} ({})".format(" / ".join(sorted(d.serial for d in group)), key)
                for key, group in groups.items()
            )
            raise UsageError(
                "multiple FTDI device groups found; specify --serial or --index: "
                + details
            )
        candidates = next(iter(groups.values()))
    else:
        serial = str(serial).strip()
        exact = [d for d in devices if d.serial == serial]
        if exact:
            if len(exact) == 1:
                # A port-suffixed serial already names one interface.
                return exact[0]
            candidates = exact
        elif serial in groups:
            candidates = groups[serial]
        else:
            # A user may provide the base serial for a port-suffixed list.
            prefixes = [
                d
                for d in devices
                if d.serial.startswith(serial) and len(d.serial) == len(serial) + 1
            ]
            if not prefixes:
                raise DeviceNotFoundError(
                    "no FTDI device with serial {!r} (found: {})".format(
                        serial,
                        ", ".join(sorted({d.serial or "<unknown>" for d in devices})),
                    )
                )
            candidates = prefixes
    return _pick_channel(candidates, channel)


def validate_open_candidate(device):
    # On Linux the D2XX device-list fields are blank and Flags bit 0 is set
    # while ftdi_sio owns the interface.  Report that actionable condition
    # before complaining about the resulting UNKNOWN device type.
    if device.is_open:
        raise DeviceBusyError(
            "FTDI interface {} (serial {!r}) is already open. Another process "
            "or the Linux ftdi_sio driver may own it. The CLI does not run "
            "sudo and does not unbind interfaces automatically; see "
            "docs/LINUX_USAGE.md for the manual unbind procedure.".format(
                device.index, device.serial or "<unavailable>"
            )
        )
    if not device.mpsse_capable:
        raise UsageError(
            "device index {} is {}; gwriter needs an MPSSE-capable FTDI "
            "(FT2232C/D/H, FT4232H or FT232H)".format(
                device.index, device.type_name
            )
        )
    return device
