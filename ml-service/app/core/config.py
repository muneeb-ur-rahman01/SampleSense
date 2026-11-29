"""Service configuration from environment variables."""

from __future__ import annotations

import os
import sys
from dataclasses import dataclass
from pathlib import Path

SERVICE_ROOT = Path(__file__).resolve().parents[2]  # ml-service/

# Make ml-service/src importable (feature engineering and the classes stored inside the model artifact).
if str(SERVICE_ROOT / "src") not in sys.path:
    sys.path.insert(0, str(SERVICE_ROOT / "src"))


@dataclass(frozen=True)
class Settings:
    model_dir: Path
    api_key: str | None
    require_api_key: bool
    enable_docs: bool
    max_body_bytes: int

    @staticmethod
    def from_env() -> "Settings":
        return Settings(
            model_dir=Path(os.getenv("SAMPLESENSE_ML_MODEL_DIR", SERVICE_ROOT / "models")),
            api_key=os.getenv("SAMPLESENSE_ML_API_KEY") or None,
            # Only for local experiments: set SAMPLESENSE_ML_REQUIRE_API_KEY=false to disable the key check.
            require_api_key=os.getenv("SAMPLESENSE_ML_REQUIRE_API_KEY", "true").lower() != "false",
            # /docs and /openapi.json describe the internal API; off unless explicitly enabled for local work.
            enable_docs=os.getenv("SAMPLESENSE_ML_ENABLE_DOCS", "false").lower() == "true",
            max_body_bytes=int(os.getenv("SAMPLESENSE_ML_MAX_BODY_BYTES", "65536")),
        )
