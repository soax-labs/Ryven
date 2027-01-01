from datetime import date
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest import TestCase

from downloads import change, installers, report


class Downloads(TestCase):
    def test_snapshots(self):
        asset = dict(name="Ryven.exe", id=7, state="uploaded", created_at="2027-01-01", download_count=4)
        release = dict(tag_name="v2.1.0", draft=False, assets=[asset, dict(asset, name="debug.zip", id=9)])
        rows = installers([release, dict(release, draft=True, assets=[dict(asset, id=10)])])
        self.assertEqual(list(rows), ["7"])
        later = {"7": dict(rows["7"], downloads=11)}
        self.assertEqual(change(rows, later, "2027-01-01"), "—")
        self.assertEqual(change(later, {}, "2026-12-31"), "+11")
        with TemporaryDirectory() as d:
            report(Path(d), rows, "v2.1.0", date(2027, 1, 1))
            for _ in range(2):
                report(Path(d), later, "v2.1.0", date(2027, 1, 8))
            self.assertIn("| 11 | +7 | — |", Path(d, "README.md").read_text(encoding="utf8"))
