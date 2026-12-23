import hashlib
import importlib.util
import json
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import numpy as np
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.metrics.pairwise import cosine_similarity


MODEL_VERSION = "tfidf-1.0.0"
DEFAULT_EMBEDDING_MODEL = "sentence-transformers/paraphrase-multilingual-MiniLM-L12-v2"
SERVICE_ROOT = Path(__file__).resolve().parent
CATALOGUE_PATH = SERVICE_ROOT.parent / "data" / "catalogue.json"
PUBLISHED_DIR = SERVICE_ROOT / "data" / "published"
INDEX_DIR = PUBLISHED_DIR / "index"
ACTIVE_MANIFEST_PATH = PUBLISHED_DIR / "active.json"


@dataclass(frozen=True)
class RankedProduct:
    id: str
    score: float
    rank: int


def compute_catalogue_fingerprint(catalogue_path: Path = CATALOGUE_PATH) -> str:
    return hashlib.sha256(catalogue_path.read_bytes()).hexdigest()[:12]


def embeddings_package_available() -> bool:
    return importlib.util.find_spec("sentence_transformers") is not None


class CatalogueSearch:
    def __init__(
        self,
        catalogue_path: Path = CATALOGUE_PATH,
        active_manifest_path: Path = ACTIVE_MANIFEST_PATH,
        index_dir: Path = INDEX_DIR,
    ) -> None:
        self._catalogue_path = catalogue_path
        self._active_manifest_path = active_manifest_path
        self._index_dir = index_dir
        self._products: list[dict[str, Any]] = []
        self._vectorizer: TfidfVectorizer | None = None
        self._document_vectors: Any = None
        self._embedding_matrix: np.ndarray | None = None
        self._embedding_model: Any = None
        self._embedding_model_name: str = DEFAULT_EMBEDDING_MODEL

        self.mode: str = "tfidf"
        self.model_version: str = MODEL_VERSION
        self.catalogue_fingerprint: str = compute_catalogue_fingerprint(catalogue_path)
        self.index_version: str = f"catalogue-{self.catalogue_fingerprint}"
        self.published_at: str | None = None
        self.previous_version: str | None = None

        self.reload()

    def reload(self) -> None:
        catalogue_bytes = self._catalogue_path.read_bytes()
        catalogue: dict[str, Any] = json.loads(catalogue_bytes)
        products = catalogue.get("products")
        if not isinstance(products, list):
            raise ValueError("Catalogue must contain a products array.")

        parsed_products: list[dict[str, Any]] = []
        documents: list[str] = []
        for product in products:
            if not isinstance(product, dict):
                raise ValueError("Every catalogue product must be an object.")
            product_id = product.get("id")
            search_text = product.get("searchText")
            if not isinstance(product_id, str) or not isinstance(search_text, str):
                raise ValueError("Every product must have string id and searchText fields.")
            parsed_products.append(product)
            documents.append(search_text)

        if not documents:
            raise ValueError("Catalogue must contain at least one product.")

        self._products = parsed_products
        self.catalogue_fingerprint = hashlib.sha256(catalogue_bytes).hexdigest()[:12]

        self._vectorizer = TfidfVectorizer(
            lowercase=True,
            strip_accents="unicode",
            ngram_range=(1, 2),
            sublinear_tf=True,
            token_pattern=r"(?u)\b\w\w+\b",
        )
        self._document_vectors = self._vectorizer.fit_transform(documents)
        self._embedding_matrix = None
        self._embedding_model = None

        self.mode = "tfidf"
        self.model_version = MODEL_VERSION
        self.index_version = f"catalogue-{self.catalogue_fingerprint}"
        self.published_at = None
        self.previous_version = None

        self._try_load_active_manifest()

    def _try_load_active_manifest(self) -> None:
        if not self._active_manifest_path.exists():
            return

        active = json.loads(self._active_manifest_path.read_text(encoding="utf-8"))
        active_version = active.get("active_version")
        self.previous_version = active.get("previous_version")
        if not isinstance(active_version, str) or not active_version:
            return

        bundle_dir = self._index_dir / active_version
        manifest_path = bundle_dir / "manifest.json"
        if not manifest_path.exists():
            return

        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        if manifest.get("catalogue_fingerprint") != self.catalogue_fingerprint:
            return

        manifest_ids = manifest.get("product_ids")
        if manifest_ids != [p["id"] for p in self._products]:
            return

        manifest_mode = manifest.get("mode", "tfidf")
        if manifest_mode == "nvidia":
            from nvidia_client import NvidiaConfig

            vectors_path = bundle_dir / "embeddings.npy"
            if vectors_path.exists() and NvidiaConfig.from_env().is_configured:
                self._embedding_matrix = np.load(vectors_path)
                self._embedding_model_name = manifest.get("model_name", "")
                self.mode = "embeddings"
                self.model_version = manifest.get("model_version", self._embedding_model_name)
            else:
                return
        elif manifest_mode == "embeddings":
            vectors_path = bundle_dir / "embeddings.npy"
            if vectors_path.exists() and embeddings_package_available():
                self._embedding_matrix = np.load(vectors_path)
                self._embedding_model_name = manifest.get(
                    "model_name", DEFAULT_EMBEDDING_MODEL
                )
                self.mode = "embeddings"
                self.model_version = manifest.get("model_version", self._embedding_model_name)
            else:
                return
        else:
            self.mode = "tfidf"
            self.model_version = manifest.get("model_version", MODEL_VERSION)

        self.index_version = active_version
        self.published_at = manifest.get("published_at")

    @property
    def document_count(self) -> int:
        return len(self._products)

    @property
    def product_ids(self) -> tuple[str, ...]:
        return tuple(product["id"] for product in self._products)

    @property
    def can_rollback(self) -> bool:
        if not self.previous_version:
            return False
        return (self._index_dir / self.previous_version / "manifest.json").exists()

    def _encode_query_embedding(self, text: str) -> np.ndarray:
        if "/" in self._embedding_model_name and not embeddings_package_available():
            from nvidia_client import NvidiaClient

            client = NvidiaClient()
            return client.embed([text], model=self._embedding_model_name, input_type="query")[0]
        if self._embedding_model is None:
            sentence_transformers = importlib.import_module("sentence_transformers")
            self._embedding_model = sentence_transformers.SentenceTransformer(
                self._embedding_model_name
            )
        vector = self._embedding_model.encode(
            [text], normalize_embeddings=True, convert_to_numpy=True
        )
        return vector[0]

    def search(
        self,
        text: str,
        admissible_ids: list[str] | tuple[str, ...],
        max_results: int,
    ) -> list[RankedProduct]:
        if not admissible_ids or max_results < 1:
            return []

        if self.mode == "embeddings" and self._embedding_matrix is not None:
            query_vec = self._encode_query_embedding(text)
            scores = np.dot(self._embedding_matrix, query_vec)
        else:
            assert self._vectorizer is not None
            query_vector = self._vectorizer.transform([text])
            scores = cosine_similarity(self._document_vectors, query_vector).ravel()

        admissible = set(admissible_ids)
        ranked = [
            (product["id"], float(max(0.0, min(1.0, score))))
            for product, score in zip(self._products, scores, strict=True)
            if product["id"] in admissible and score > 0
        ]
        ranked.sort(key=lambda result: (-result[1], result[0]))

        return [
            RankedProduct(id=product_id, score=round(score, 6), rank=rank)
            for rank, (product_id, score) in enumerate(ranked[:max_results], start=1)
        ]
