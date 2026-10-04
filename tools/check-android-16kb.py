#!/usr/bin/env python3
"""Read-only checks for ELF LOAD and APK ZIP alignment of 64-bit native libraries."""
import argparse
import struct
import sys
import zipfile
from pathlib import Path

PAGE_SIZE = 16384
ABIS = {"arm64-v8a", "x86_64"}


def check_elf(data):
    if len(data) < 64 or data[:6] != b"\x7fELF\x02\x01":
        raise ValueError("Expected a little-endian ELF64 library")
    header = struct.unpack_from("<16sHHIQQQIHHHHHH", data)
    offset, size, count = header[5], header[9], header[10]
    if size < 56 or count == 0 or offset + size * count > len(data):
        raise ValueError("Invalid ELF program headers")
    errors = []
    loads = 0
    for index in range(count):
        kind, _, file_offset, virtual_address, _, _, _, alignment = struct.unpack_from("<IIQQQQQQ", data, offset + index * size)
        if kind != 1:  # PT_LOAD
            continue
        loads += 1
        if alignment < PAGE_SIZE or alignment & (alignment - 1):
            errors.append(f"LOAD[{index}] alignment={alignment:#x}, needs >=0x4000")
        if file_offset % PAGE_SIZE != virtual_address % PAGE_SIZE:
            errors.append(f"LOAD[{index}] file/virtual offsets disagree modulo 16KB")
    if not loads:
        raise ValueError("No ELF LOAD segments")
    return errors


def inspect_apk(path):
    results = []
    with zipfile.ZipFile(path) as apk, open(path, "rb") as raw:
        for entry in apk.infolist():
            parts = entry.filename.split("/")
            if len(parts) != 3 or parts[0] != "lib" or parts[1] not in ABIS or not parts[2].endswith(".so"):
                continue
            errors = check_elf(apk.read(entry))
            raw.seek(entry.header_offset)
            header = raw.read(30)
            if len(header) != 30 or header[:4] != b"PK\x03\x04":
                raise ValueError("Invalid ZIP local header")
            name_length, extra_length = struct.unpack_from("<HH", header, 26)
            data_offset = entry.header_offset + 30 + name_length + extra_length
            if entry.compress_type == zipfile.ZIP_STORED and data_offset % PAGE_SIZE:
                errors.append(f"ZIP data offset={data_offset:#x} is not 16KB aligned")
            results.append((entry.filename, errors))
    if not results:
        raise ValueError("APK contains no arm64-v8a/x86_64 native libraries")
    return results


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk", type=Path)
    args = parser.parse_args()
    try:
        results = inspect_apk(args.apk)
    except (OSError, ValueError, zipfile.BadZipFile, struct.error) as error:
        print(f"ERROR: {error}", file=sys.stderr)
        return 2
    for name, errors in results:
        print(f"{'FAIL' if errors else 'PASS'} {name}")
        for error in errors:
            print(f"  {error}")
    print("ELF/ZIP checks only; a 16KB device run is still required.")
    return 1 if any(errors for _, errors in results) else 0


if __name__ == "__main__":
    sys.exit(main())
