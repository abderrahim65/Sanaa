import unittest
from pathlib import Path

from search import CatalogueSearch


class CatalogueSearchTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.index = CatalogueSearch()

    def test_french_natural_language_finds_the_matching_storage_table(self) -> None:
        results = self.index.search(
            "petite table de salon avec rangement",
            [product["id"] for product in self.index._products],
            5,
        )

        self.assertTrue(results)
        self.assertEqual(results[0].id, "fb88481f-a79d-5ca1-81d0-bef717478c11")
        self.assertEqual([result.rank for result in results], list(range(1, len(results) + 1)))

    def test_search_never_returns_products_outside_admissible_ids(self) -> None:
        excluded_id = "fb88481f-a79d-5ca1-81d0-bef717478c11"
        admissible_ids = [
            product["id"]
            for product in self.index._products
            if product["id"] != excluded_id
        ]

        results = self.index.search("table salon rangement", admissible_ids, 12)

        self.assertNotIn(excluded_id, {result.id for result in results})
        self.assertTrue(all(result.id in admissible_ids for result in results))

    def test_unknown_or_empty_admissible_ids_produce_no_results(self) -> None:
        self.assertEqual(self.index.search("table", [], 5), [])
        self.assertEqual(self.index.search("table", ["not-a-catalogue-id"], 5), [])

    def test_equal_catalogue_content_has_a_stable_index_version(self) -> None:
        second_index = CatalogueSearch(Path(__file__).resolve().parents[2] / "data" / "catalogue.json")

        self.assertEqual(self.index.index_version, second_index.index_version)


if __name__ == "__main__":
    unittest.main()
