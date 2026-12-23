import json
import unittest
from io import BytesIO
from unittest.mock import patch

import numpy as np

from nvidia_client import NvidiaClient, NvidiaConfig


class _FakeResponse(BytesIO):
    def __enter__(self):
        return self

    def __exit__(self, *_args):
        return False


class NvidiaClientTests(unittest.TestCase):
    def test_public_status_never_exposes_api_key(self) -> None:
        cfg = NvidiaConfig(
            api_key="nvapi-secret-value",
            base_url="https://integrate.api.nvidia.com/v1",
            embedding_model="nvidia/nv-embedqa-e5-v5",
            chat_model="meta/llama-3.1-8b-instruct",
            timeout_seconds=10,
        )
        status = cfg.public_status()
        self.assertTrue(status["configured"])
        self.assertNotIn("nvapi-secret-value", json.dumps(status))
        self.assertNotIn("api_key", status)

    def test_missing_api_key_raises_clean_error(self) -> None:
        client = NvidiaClient(
            NvidiaConfig(
                api_key="",
                base_url="https://integrate.api.nvidia.com/v1",
                embedding_model="nvidia/nv-embedqa-e5-v5",
                chat_model="meta/llama-3.1-8b-instruct",
                timeout_seconds=5,
            )
        )
        with self.assertRaisesRegex(RuntimeError, "NVIDIA_API_KEY"):
            client.embed(["table en chêne"])

    def test_embed_normalizes_vectors_and_orders_by_index(self) -> None:
        client = NvidiaClient(
            NvidiaConfig(
                api_key="nvapi-test",
                base_url="https://integrate.api.nvidia.com/v1",
                embedding_model="nvidia/nv-embedqa-e5-v5",
                chat_model="meta/llama-3.1-8b-instruct",
                timeout_seconds=5,
            )
        )
        payload = {
            "data": [
                {"index": 1, "embedding": [0.0, 4.0]},
                {"index": 0, "embedding": [3.0, 0.0]},
            ]
        }
        with patch("urllib.request.urlopen", return_value=_FakeResponse(json.dumps(payload).encode("utf-8"))):
            matrix = client.embed(["a", "b"], input_type="passage")

        self.assertEqual(matrix.shape, (2, 2))
        np.testing.assert_allclose(matrix[0], [1.0, 0.0], atol=1e-5)
        np.testing.assert_allclose(matrix[1], [0.0, 1.0], atol=1e-5)

    def test_chat_returns_content_and_model(self) -> None:
        client = NvidiaClient(
            NvidiaConfig(
                api_key="nvapi-test",
                base_url="https://integrate.api.nvidia.com/v1",
                embedding_model="nvidia/nv-embedqa-e5-v5",
                chat_model="meta/llama-3.1-8b-instruct",
                timeout_seconds=5,
            )
        )
        payload = {
            "model": "meta/llama-3.1-8b-instruct",
            "choices": [{"message": {"content": "Bonjour de SANAA"}}],
            "usage": {"total_tokens": 12},
        }
        with patch("urllib.request.urlopen", return_value=_FakeResponse(json.dumps(payload).encode("utf-8"))):
            result = client.chat([{"role": "user", "content": "Salut"}])

        self.assertEqual(result["content"], "Bonjour de SANAA")
        self.assertEqual(result["model"], "meta/llama-3.1-8b-instruct")


if __name__ == "__main__":
    unittest.main()
