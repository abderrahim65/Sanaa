"""Minimal, dependency-free NVIDIA Build (OpenAI-compatible) API client.

Reads configuration from environment variables or `ai-service/.env`.
Never logs or returns API keys.
"""

from __future__ import annotations

import json
import os
import urllib.error
import urllib.request
from dataclasses import dataclass
from pathlib import Path
from typing import Any

import numpy as np

ENV_FILE = Path(__file__).resolve().parent / ".env"
DEFAULT_BASE_URL = "https://integrate.api.nvidia.com/v1"
DEFAULT_EMBEDDING_MODEL = "nvidia/llama-3.2-nv-embedqa-1b-v1"
DEFAULT_CHAT_MODEL = "meta/llama-3.1-8b-instruct"


def load_dotenv(path: Path = ENV_FILE) -> None:
    if not path.exists():
        return
    for raw_line in path.read_text(encoding="utf-8").splitlines():
        line = raw_line.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, value = line.split("=", 1)
        key = key.strip()
        value = value.strip().strip('"').strip("'")
        if key and key not in os.environ:
            os.environ[key] = value


@dataclass(frozen=True)
class NvidiaConfig:
    api_key: str
    base_url: str
    embedding_model: str
    chat_model: str
    timeout_seconds: float

    @property
    def is_configured(self) -> bool:
        return bool(self.api_key)

    @classmethod
    def from_env(cls) -> NvidiaConfig:
        load_dotenv()
        return cls(
            api_key=os.environ.get("NVIDIA_API_KEY", "").strip(),
            base_url=os.environ.get("NVIDIA_BASE_URL", DEFAULT_BASE_URL).strip().rstrip("/"),
            embedding_model=os.environ.get("NVIDIA_EMBEDDING_MODEL", DEFAULT_EMBEDDING_MODEL).strip(),
            chat_model=os.environ.get("NVIDIA_CHAT_MODEL", DEFAULT_CHAT_MODEL).strip(),
            timeout_seconds=float(os.environ.get("NVIDIA_TIMEOUT_SECONDS", "15")),
        )

    def public_status(self) -> dict[str, Any]:
        return {
            "configured": self.is_configured,
            "base_url": self.base_url,
            "embedding_model": self.embedding_model,
            "chat_model": self.chat_model,
        }


class NvidiaClient:
    def __init__(self, config: NvidiaConfig | None = None) -> None:
        self.config = config or NvidiaConfig.from_env()

    def _post(self, path: str, payload: dict[str, Any]) -> dict[str, Any]:
        if not self.config.is_configured:
            raise RuntimeError("NVIDIA_API_KEY is not configured.")

        url = f"{self.config.base_url}{path}"
        body = json.dumps(payload).encode("utf-8")
        request = urllib.request.Request(
            url,
            data=body,
            method="POST",
            headers={
                "Authorization": f"Bearer {self.config.api_key}",
                "Content-Type": "application/json",
                "Accept": "application/json",
            },
        )
        try:
            with urllib.request.urlopen(request, timeout=self.config.timeout_seconds) as response:
                return json.loads(response.read().decode("utf-8"))
        except urllib.error.HTTPError as exc:
            detail = exc.read().decode("utf-8", errors="replace")[:300]
            raise RuntimeError(f"NVIDIA API HTTP {exc.code}: {detail}") from exc
        except urllib.error.URLError as exc:
            raise RuntimeError(f"NVIDIA API unreachable: {exc.reason}") from exc

    def embed(
        self,
        texts: list[str],
        model: str | None = None,
        input_type: str = "query",
    ) -> np.ndarray:
        if not texts:
            return np.empty((0, 0), dtype=np.float32)

        payload: dict[str, Any] = {
            "input": texts,
            "model": model or self.config.embedding_model,
            "input_type": input_type,
            "encoding_format": "float",
            "truncate": "END",
        }
        data = self._post("/embeddings", payload)
        items = data.get("data")
        if not isinstance(items, list) or len(items) != len(texts):
            raise RuntimeError("Invalid embeddings response from NVIDIA API.")

        ordered = sorted(items, key=lambda item: item.get("index", 0))
        matrix = np.array([item["embedding"] for item in ordered], dtype=np.float32)
        norms = np.linalg.norm(matrix, axis=1, keepdims=True)
        norms[norms == 0] = 1.0
        return matrix / norms

    def chat(
        self,
        messages: list[dict[str, str]],
        model: str | None = None,
        temperature: float = 0.2,
        max_tokens: int = 512,
    ) -> dict[str, Any]:
        payload: dict[str, Any] = {
            "model": model or self.config.chat_model,
            "messages": messages,
            "temperature": temperature,
            "max_tokens": max_tokens,
        }
        data = self._post("/chat/completions", payload)
        choices = data.get("choices") or []
        content = ""
        if choices and isinstance(choices[0], dict):
            content = choices[0].get("message", {}).get("content", "")
        return {
            "model": data.get("model", payload["model"]),
            "content": content,
            "usage": data.get("usage"),
        }
