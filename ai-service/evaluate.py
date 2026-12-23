import argparse
import concurrent.futures
import importlib.util
import json
import math
from dataclasses import dataclass
from pathlib import Path
from time import perf_counter
from typing import Any

from search import CatalogueSearch


EVALUATION_PATH = Path(__file__).resolve().parent / "evaluation" / "queries.json"


@dataclass(frozen=True)
class EvaluationCase:
    query: str
    relevant_ids: tuple[str, ...]
    split: str = "all"


def load_cases(
    path: Path = EVALUATION_PATH,
    split: str = "all",
) -> tuple[str, list[EvaluationCase]]:
    data: dict[str, Any] = json.loads(path.read_text(encoding="utf-8"))
    version = data.get("version")
    raw_cases = data.get("cases")
    if not isinstance(version, str) or not isinstance(raw_cases, list) or not raw_cases:
        raise ValueError("Evaluation data must include a version and non-empty cases array.")

    cases: list[EvaluationCase] = []
    for raw_case in raw_cases:
        if not isinstance(raw_case, dict):
            raise ValueError("Every evaluation case must be an object.")
        case_split = raw_case.get("split", "all")
        if split != "all" and case_split != split:
            continue
        query = raw_case.get("query")
        relevant_ids = raw_case.get("relevant_ids")
        if (
            not isinstance(query, str)
            or not query.strip()
            or not isinstance(relevant_ids, list)
            or not relevant_ids
            or any(not isinstance(product_id, str) or not product_id for product_id in relevant_ids)
            or len(set(relevant_ids)) != len(relevant_ids)
        ):
            raise ValueError("Each case needs a query and unique, non-empty relevant_ids.")
        cases.append(EvaluationCase(query.strip(), tuple(relevant_ids), str(case_split)))

    if not cases:
        raise ValueError(f"No evaluation cases found for split '{split}'.")

    return version, cases


def ranking_metrics(
    ranked_ids: list[str],
    relevant_ids: set[str],
    k: int,
) -> tuple[float, float, float]:
    if k < 1:
        raise ValueError("k must be at least 1.")

    hits = [
        rank
        for rank, product_id in enumerate(ranked_ids[:k], start=1)
        if product_id in relevant_ids
    ]
    recall = len(hits) / len(relevant_ids) if relevant_ids else 0.0
    reciprocal_rank = 1 / hits[0] if hits else 0.0
    dcg = sum(1 / math.log2(rank + 1) for rank in hits)
    ideal_hits = min(len(relevant_ids), k)
    ideal_dcg = sum(1 / math.log2(rank + 1) for rank in range(1, ideal_hits + 1))
    ndcg = dcg / ideal_dcg if ideal_dcg else 0.0
    return recall, reciprocal_rank, ndcg


def _percentile(values: list[float], pct: float) -> float:
    if not values:
        return 0.0
    ordered = sorted(values)
    idx = max(0, min(len(ordered) - 1, math.ceil(len(ordered) * pct) - 1))
    return round(ordered[idx], 3)


def benchmark_latency(
    index: CatalogueSearch,
    cases: list[EvaluationCase],
    k: int = 5,
    workers: int = 5,
) -> dict[str, float]:
    admissible = index.product_ids
    # Warm-up query
    index.search(cases[0].query, admissible, k)

    def run_one(query: str) -> float:
        started = perf_counter()
        index.search(query, admissible, k)
        return (perf_counter() - started) * 1000.0

    with concurrent.futures.ThreadPoolExecutor(max_workers=workers) as pool:
        durations = list(pool.map(run_one, [c.query for c in cases]))

    return {
        "workers": float(workers),
        "p50_ms": _percentile(durations, 0.50),
        "p95_ms": _percentile(durations, 0.95),
        "max_ms": round(max(durations), 3),
    }


def evaluate(
    index: CatalogueSearch,
    cases: list[EvaluationCase],
    k: int = 5,
    with_benchmark: bool = False,
) -> dict[str, Any]:
    if k < 1:
        raise ValueError("k must be at least 1.")
    if not cases:
        raise ValueError("At least one evaluation case is required.")

    known_ids = set(index.product_ids)
    rows = []
    for case in cases:
        unknown_ids = set(case.relevant_ids) - known_ids
        if unknown_ids:
            raise ValueError(f"Unknown relevant product IDs: {', '.join(sorted(unknown_ids))}")

        results = index.search(case.query, index.product_ids, k)
        ranked_ids = [result.id for result in results]
        relevant = set(case.relevant_ids)
        recall, reciprocal_rank, ndcg = ranking_metrics(ranked_ids, relevant, k)

        rows.append({
            "split": case.split,
            "query": case.query,
            "retrieved_ids": ranked_ids,
            "recall_at_k": recall,
            "mrr_at_k": reciprocal_rank,
            "ndcg_at_k": ndcg,
        })

    report: dict[str, Any] = {
        "mode": index.mode,
        "model_version": index.model_version,
        "index_version": index.index_version,
        "catalogue_fingerprint": index.catalogue_fingerprint,
        "k": k,
        "query_count": len(rows),
        "recall_at_k": round(sum(row["recall_at_k"] for row in rows) / len(rows), 4),
        "mrr_at_k": round(sum(row["mrr_at_k"] for row in rows) / len(rows), 4),
        "ndcg_at_k": round(sum(row["ndcg_at_k"] for row in rows) / len(rows), 4),
        "cases": rows,
    }
    if with_benchmark:
        report["latency"] = benchmark_latency(index, cases, k=k, workers=5)
    return report


def _log_mlflow(report: dict[str, Any]) -> None:
    if importlib.util.find_spec("mlflow") is None:
        return
    mlflow: Any = importlib.import_module("mlflow")

    tracking_dir = Path(__file__).resolve().parent / "mlruns"
    mlflow.set_tracking_uri(tracking_dir.as_uri())
    mlflow.set_experiment("sanaa-search-evaluation")
    with mlflow.start_run(run_name=f"{report['mode']}-{report.get('split', 'all')}"):
        mlflow.log_params({
            "mode": report["mode"],
            "model_version": report["model_version"],
            "index_version": report["index_version"],
            "k": report["k"],
            "query_count": report["query_count"],
        })
        metrics = {
            "recall_at_k": report["recall_at_k"],
            "mrr_at_k": report["mrr_at_k"],
            "ndcg_at_k": report["ndcg_at_k"],
        }
        if "latency" in report:
            metrics["p50_ms"] = report["latency"]["p50_ms"]
            metrics["p95_ms"] = report["latency"]["p95_ms"]
        mlflow.log_metrics(metrics)


def main() -> None:
    parser = argparse.ArgumentParser(description="Evaluate the catalogue search engine.")
    parser.add_argument("--k", type=int, default=5, help="Ranking cutoff (default: 5).")
    parser.add_argument("--split", choices=["all", "dev", "val", "test"], default="all")
    parser.add_argument("--dataset", type=Path, default=EVALUATION_PATH)
    parser.add_argument("--benchmark", action="store_true", help="Measure warm 5-worker latency.")
    parser.add_argument("--mlflow", action="store_true", help="Log metrics to local MLflow if installed.")
    args = parser.parse_args()

    version, cases = load_cases(args.dataset, split=args.split)
    report = evaluate(CatalogueSearch(), cases, args.k, with_benchmark=args.benchmark)
    report["evaluation_set_version"] = version
    report["split"] = args.split
    if args.mlflow:
        _log_mlflow(report)
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
