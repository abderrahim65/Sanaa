import unittest

from evaluate import EvaluationCase, evaluate, load_cases, ranking_metrics
from search import CatalogueSearch


class SearchEvaluationTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls) -> None:
        cls.index = CatalogueSearch()

    def test_evaluation_labels_reference_catalogue_products(self) -> None:
        version, cases = load_cases()
        self.assertEqual(version, "1.0.0")
        self.assertEqual(len(cases), 100)

        report = evaluate(self.index, cases)

        self.assertEqual(report["query_count"], 100)
        self.assertGreaterEqual(report["recall_at_k"], 0)
        self.assertLessEqual(report["recall_at_k"], 1)
        self.assertGreaterEqual(report["mrr_at_k"], 0)
        self.assertLessEqual(report["mrr_at_k"], 1)
        self.assertGreaterEqual(report["ndcg_at_k"], 0)
        self.assertLessEqual(report["ndcg_at_k"], 1)

    def test_evaluation_rejects_unknown_relevance_ids(self) -> None:
        case = EvaluationCase("a query", ("not-a-catalogue-id",))

        with self.assertRaisesRegex(ValueError, "Unknown relevant product IDs"):
            evaluate(self.index, [case])

    def test_evaluation_requires_a_positive_cutoff(self) -> None:
        case = EvaluationCase("a query", (self.index.product_ids[0],))

        with self.assertRaisesRegex(ValueError, "k must be at least 1"):
            evaluate(self.index, [case], k=0)

    def test_ranking_metrics_respect_order_and_cutoff(self) -> None:
        recall, mrr, ndcg = ranking_metrics(
            ["irrelevant", "target", "outside-cutoff"],
            {"target"},
            k=2,
        )

        self.assertEqual(recall, 1)
        self.assertEqual(mrr, 0.5)
        self.assertAlmostEqual(ndcg, 1 / 1.584962500721156)

    def test_ranking_metrics_return_zero_when_no_relevant_item_is_retrieved(self) -> None:
        self.assertEqual(
            ranking_metrics(["first", "second"], {"target"}, k=2),
            (0, 0, 0),
        )


if __name__ == "__main__":
    unittest.main()
