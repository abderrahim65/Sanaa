"""Reproducible index publishing and atomic rollback for SANAA AI search.

Usage:
  python scripts/publish_index.py --mode tfidf
  python scripts/publish_index.py --mode embeddings --model sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2
  python scripts/publish_index.py --rollback
"""

import argparse
import hashlib
import importlib.util
import json
import os
import sys
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

import numpy as np

SERVICE_ROOT = Path(__file__).resolve().parents[1]
if str(SERVICE_ROOT) not in sys.path:
    sys.path.insert(0, str(SERVICE_ROOT))

from search import (  # noqa: E402
    ACTIVE_MANIFEST_PATH,
    CATALOGUE_PATH,
    DEFAULT_EMBEDDING_MODEL,
    INDEX_DIR,
    MODEL_VERSION,
)


def _atomic_write_json(path: Path, payload: dict[str, Any]) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp_path = path.with_suffix(path.suffix + ".tmp")
    tmp_path.write_text(
        json.dumps(payload, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8",
    )
    os.replace(tmp_path, path)


def _log_mlflow_if_available(manifest: dict[str, Any], metrics: dict[str, float] | None = None) -> None:
    if importlib.util.find_spec("mlflow") is None:
        return
    mlflow: Any = importlib.import_module("mlflow")

    tracking_dir = SERVICE_ROOT / "mlruns"
    mlflow.set_tracking_uri(tracking_dir.as_uri())
    mlflow.set_experiment("sanaa-search-indexing")
    with mlflow.start_run(run_name=manifest["index_version"]):
        mlflow.log_params(
            {
                "mode": manifest["mode"],
                "model_version": manifest["model_version"],
                "catalogue_fingerprint": manifest["catalogue_fingerprint"],
                "document_count": manifest["document_count"],
            }
        )
        if metrics:
            mlflow.log_metrics(metrics)


def publish(
    mode: str = "tfidf",
    model_name: str = DEFAULT_EMBEDDING_MODEL,
    catalogue_path: Path = CATALOGUE_PATH,
    index_dir: Path = INDEX_DIR,
    active_manifest_path: Path = ACTIVE_MANIFEST_PATH,
) -> dict[str, Any]:
    catalogue_bytes = catalogue_path.read_bytes()
    catalogue = json.loads(catalogue_bytes)
    products = catalogue.get("products")
    if not isinstance(products, list) or not products:
        raise ValueError("Catalogue must contain a non-empty products array.")

    fingerprint = hashlib.sha256(catalogue_bytes).hexdigest()[:12]
    timestamp = datetime.now(timezone.utc).strftime("%Y%m%dT%H%M%SZ")
    index_version = f"{timestamp}-{fingerprint}"
    bundle_dir = index_dir / index_version
    bundle_dir.mkdir(parents=True, exist_ok=True)

    product_ids = [p["id"] for p in products]
    texts = [p["searchText"] for p in products]

    if mode == "nvidia":
        from nvidia_client import NvidiaClient

        client = NvidiaClient()
        embeddings = client.embed(texts, model=model_name or None, input_type="passage")
        np.save(bundle_dir / "embeddings.npy", embeddings.astype(np.float32))
        model_version = model_name or client.config.embedding_model
    elif mode == "embeddings":
        if importlib.util.find_spec("sentence_transformers") is None:
            raise RuntimeError(
                "sentence-transformers is not installed. Run with --mode tfidf or install optional dependencies."
            )
        sentence_transformers = importlib.import_module("sentence_transformers")
        model = sentence_transformers.SentenceTransformer(model_name)
        embeddings = model.encode(
            texts, normalize_embeddings=True, convert_to_numpy=True, show_progress_bar=False
        )
        np.save(bundle_dir / "embeddings.npy", embeddings.astype(np.float32))
        model_version = f"{model_name.split('/')[-1]}@{getattr(model, '_model_card_vars', {}).get('revision', 'local')}"
    elif mode == "tfidf":
        model_version = MODEL_VERSION
    else:
        raise ValueError(f"Unsupported mode: {mode}")

    manifest: dict[str, Any] = {
        "index_version": index_version,
        "mode": mode,
        "model_name": model_name if mode in ("embeddings", "nvidia") else "tfidf",
        "model_version": model_version,
        "catalogue_fingerprint": fingerprint,
        "document_count": len(product_ids),
        "product_ids": product_ids,
        "published_at": datetime.now(timezone.utc).isoformat(),
    }
    _atomic_write_json(bundle_dir / "manifest.json", manifest)

    previous_version: str | None = None
    if active_manifest_path.exists():
        current = json.loads(active_manifest_path.read_text(encoding="utf-8"))
        prev = current.get("active_version")
        if isinstance(prev, str) and prev != index_version:
            previous_version = prev

    active_state = {
        "active_version": index_version,
        "previous_version": previous_version,
        "updated_at": manifest["published_at"],
    }
    _atomic_write_json(active_manifest_path, active_state)
    _log_mlflow_if_available(manifest)
    return manifest


def rollback(
    index_dir: Path = INDEX_DIR,
    active_manifest_path: Path = ACTIVE_MANIFEST_PATH,
) -> dict[str, Any]:
    if not active_manifest_path.exists():
        raise RuntimeError("No active index manifest found; cannot roll back.")

    current = json.loads(active_manifest_path.read_text(encoding="utf-8"))
    previous_version = current.get("previous_version")
    current_version = current.get("active_version")
    if not isinstance(previous_version, str) or not previous_version:
        raise RuntimeError("No previous index version available for rollback.")

    manifest_path = index_dir / previous_version / "manifest.json"
    if not manifest_path.exists():
        raise RuntimeError(f"Previous index bundle '{previous_version}' is missing its manifest.")

    new_state = {
        "active_version": previous_version,
        "previous_version": current_version,
        "updated_at": datetime.now(timezone.utc).isoformat(),
    }
    _atomic_write_json(active_manifest_path, new_state)
    return json.loads(manifest_path.read_text(encoding="utf-8"))


def main() -> None:
    parser = argparse.ArgumentParser(description="Publish or roll back SANAA search index.")
    parser.add_argument("--mode", choices=["tfidf", "embeddings", "nvidia"], default="tfidf")
    parser.add_argument("--model", default="")
    parser.add_argument("--rollback", action="store_true")
    args = parser.parse_args()

    result = rollback() if args.rollback else publish(mode=args.mode, model_name=args.model)
    print(json.dumps(result, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
