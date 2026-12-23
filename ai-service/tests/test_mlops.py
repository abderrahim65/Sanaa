import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from evaluate import load_cases
from scripts.publish_index import publish, rollback
from search import CATALOGUE_PATH, CatalogueSearch


class MlopsPipelineTests(unittest.TestCase):
    def test_evaluation_dataset_has_100_split_cases_with_valid_ids(self) -> None:
        catalogue = json.loads(CATALOGUE_PATH.read_text(encoding="utf-8"))
        known_ids = {p["id"] for p in catalogue["products"]}

        version, all_cases = load_cases(split="all")
        self.assertEqual(version, "1.0.0")
        self.assertEqual(len(all_cases), 100)

        for split_name, expected in (("dev", 60), ("val", 20), ("test", 20)):
            _, split_cases = load_cases(split=split_name)
            self.assertEqual(len(split_cases), expected)
            for case in split_cases:
                self.assertTrue(set(case.relevant_ids).issubset(known_ids))

    def test_r11_publish_and_atomic_rollback_keeps_consistent_version(self) -> None:
        with tempfile.TemporaryDirectory() as tmp_dir:
            root = Path(tmp_dir)
            index_dir = root / "index"
            active_path = root / "active.json"

            with patch("scripts.publish_index.datetime") as mock_dt:
                from datetime import datetime, timezone

                mock_dt.now.return_value = datetime(2026, 12, 23, 10, 0, 0, tzinfo=timezone.utc)
                first = publish(
                    mode="tfidf",
                    catalogue_path=CATALOGUE_PATH,
                    index_dir=index_dir,
                    active_manifest_path=active_path,
                )

                mock_dt.now.return_value = datetime(2026, 12, 23, 11, 0, 0, tzinfo=timezone.utc)
                second = publish(
                    mode="tfidf",
                    catalogue_path=CATALOGUE_PATH,
                    index_dir=index_dir,
                    active_manifest_path=active_path,
                )

            self.assertNotEqual(first["index_version"], second["index_version"])
            engine = CatalogueSearch(
                catalogue_path=CATALOGUE_PATH,
                active_manifest_path=active_path,
                index_dir=index_dir,
            )
            self.assertEqual(engine.index_version, second["index_version"])
            self.assertTrue(engine.can_rollback)

            reverted = rollback(index_dir=index_dir, active_manifest_path=active_path)
            self.assertEqual(reverted["index_version"], first["index_version"])

            engine.reload()
            self.assertEqual(engine.index_version, first["index_version"])
            self.assertEqual(engine.previous_version, second["index_version"])


if __name__ == "__main__":
    unittest.main()
