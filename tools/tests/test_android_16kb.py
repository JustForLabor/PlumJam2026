import importlib.util
from pathlib import Path
import struct
import tempfile
import unittest
import zipfile

spec = importlib.util.spec_from_file_location("alignment", Path(__file__).parents[1] / "check-android-16kb.py")
alignment = importlib.util.module_from_spec(spec)
spec.loader.exec_module(alignment)


def elf(page=16384, virtual_offset=0):
    header = struct.pack("<16sHHIQQQIHHHHHH", b"\x7fELF\x02\x01" + bytes(10), 3, 183, 1, 0, 64, 0, 0, 64, 56, 1, 0, 0, 0)
    return header + struct.pack("<IIQQQQQQ", 1, 5, 0, virtual_offset, 0, 120, 120, page)


class AndroidAlignmentTests(unittest.TestCase):
    def test_four_kb_load_is_rejected_even_if_zip_is_aligned(self):
        self.assertTrue(alignment.check_elf(elf(4096)))

    def test_sixteen_kb_load_is_accepted(self):
        self.assertEqual([], alignment.check_elf(elf()))

    def test_incongruent_load_offsets_are_rejected(self):
        self.assertTrue(alignment.check_elf(elf(virtual_offset=4096)))

    def test_truncated_elf_is_an_error(self):
        with self.assertRaises(ValueError):
            alignment.check_elf(elf()[:70])

    def test_apk_zip_alignment_and_compressed_library(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "game.apk"
            with zipfile.ZipFile(path, "w") as apk:
                entry = zipfile.ZipInfo("lib/arm64-v8a/aligned.so")
                padding = (-30 - len(entry.filename.encode()) - 4) % 16384
                entry.extra = struct.pack("<HH", 0xffff, padding) + bytes(padding)
                apk.writestr(entry, elf())
                apk.writestr("lib/arm64-v8a/unaligned.so", elf())
                apk.writestr("lib/arm64-v8a/compressed.so", elf(), compress_type=zipfile.ZIP_DEFLATED)
            results = dict(alignment.inspect_apk(path))
            self.assertEqual([], results[entry.filename])
            self.assertTrue(results["lib/arm64-v8a/unaligned.so"])
            self.assertEqual([], results["lib/arm64-v8a/compressed.so"])

    def test_apk_without_native_libraries_is_not_a_compatibility_pass(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / "empty.apk"
            with zipfile.ZipFile(path, "w") as apk:
                apk.writestr("AndroidManifest.xml", b"manifest")
            with self.assertRaises(ValueError):
                alignment.inspect_apk(path)


if __name__ == "__main__":
    unittest.main()
