#!/usr/bin/env python3
"""Verify/package radioPod's one-file Windows preview without executing the EXE.

This checks the PE CLR managed-resource region, not Windows media playback.
The resources ship inside the application; mutable preferences/cache do not.
"""
import argparse
import hashlib
import io
import struct
import zipfile
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RESOURCES = (
    "stations.gz", "browse.gz", "locales.tsv", "LICENSE.ipod-js",
    "src/assets/fallback-covers.gz",
)


def managed_resource_bytes(data):
    """Extract length-prefixed, 8-byte-aligned CLI managed resources."""
    def u16(offset):
        return struct.unpack_from("<H", data, offset)[0]

    def u32(offset):
        return struct.unpack_from("<I", data, offset)[0]

    if data[:2] != b"MZ":
        raise ValueError("not a PE executable")
    pe = u32(0x3C)
    if data[pe:pe + 4] != b"PE\0\0":
        raise ValueError("invalid PE signature")
    if u16(pe + 4) != 0x8664:
        raise ValueError("not an x64 executable")
    opt = pe + 24
    if u16(opt) != 0x20B or u16(opt + 68) != 2:
        raise ValueError("not an x64 Windows GUI executable")
    if u32(opt + 108) <= 14:
        raise ValueError("missing CLR directory")
    sect = opt + u16(pe + 20)

    def mapped_offset(rva, size):
        for i in range(u16(pe + 6)):
            s = sect + i * 40
            start, length, file_start = u32(s + 12), u32(s + 16), u32(s + 20)
            if start <= rva and rva + size <= start + length:
                offset = file_start + rva - start
                if offset + size <= len(data):
                    return offset
        raise ValueError("invalid or truncated PE region")

    clr = mapped_offset(u32(opt + 112 + 14 * 8), 32)
    resource_size = u32(clr + 28)
    if not resource_size:
        raise ValueError("empty managed resources")
    base = mapped_offset(u32(clr + 24), resource_size)
    position = 0
    while position < resource_size:
        if resource_size - position < 4:
            raise ValueError("truncated resource length")
        count = u32(base + position)
        end = position + 4 + count
        if end > resource_size:
            raise ValueError("truncated resource payload")
        yield data[base + position + 4:base + end]
        position = (end + 7) & ~7
        if position > resource_size:
            raise ValueError("invalid resource alignment")


def verify(data):
    actual = Counter(hashlib.sha256(blob).hexdigest() for blob in managed_resource_bytes(data))
    expected = Counter()
    for name in RESOURCES:
        payload = (ROOT / name).read_bytes()
        digest = hashlib.sha256(payload).hexdigest()
        expected[digest] += 1
        print(f"{name}: {len(payload):,} bytes SHA-256 {digest}")
    if actual != expected:
        raise ValueError("embedded resource set differs from repository inputs")
    print(f"PASS: all {len(RESOURCES)} embedded resources byte-identical; {len(data):,} byte x64 GUI EXE")


def verify_zip(archive, data):
    with zipfile.ZipFile(archive) as bundle:
        if bundle.namelist() != ["radioPod.exe"]:
            raise ValueError("archive must contain exactly radioPod.exe and no sidecars")
        if bundle.read("radioPod.exe") != data:
            raise ValueError("archived EXE differs from verified executable")
    print("PASS: ZIP contains exactly one executable; bytes match")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("exe", type=Path)
    parser.add_argument("--package", type=Path, help="write a ZIP containing only radioPod.exe")
    parser.add_argument("--check-zip", type=Path, help="check an existing one-EXE ZIP")
    args = parser.parse_args()
    data = args.exe.read_bytes()
    verify(data)
    if args.package:
        # Build in memory and validate before replacing the destination.
        buffer = io.BytesIO()
        with zipfile.ZipFile(buffer, "w", compression=zipfile.ZIP_DEFLATED) as bundle:
            bundle.writestr("radioPod.exe", data)
        result = buffer.getvalue()
        verify_zip(io.BytesIO(result), data)
        args.package.parent.mkdir(parents=True, exist_ok=True)
        args.package.write_bytes(result)
    if args.check_zip:
        verify_zip(args.check_zip, data)
    print("EXE SHA-256:", hashlib.sha256(data).hexdigest())


if __name__ == "__main__":
    main()
