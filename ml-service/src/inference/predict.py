"""
SampleSense - model loading and single-specimen inference (used by the FastAPI service).

Security: joblib/pickle executes code when loading, so only load artifacts produced by train_model.py from a
trusted directory. The SHA-256 recorded in metadata.json is verified before loading (detects corrupted or
swapped files; it is an integrity check, not a signature).
"""

from __future__ import annotations

import hashlib
import json
from pathlib import Path

import joblib

from feature_engineering.build_features import features_frame


class ModelIntegrityError(RuntimeError):
    pass


class Predictor:
    def __init__(self, model_dir: Path):
        metadata_path, artifact_path = model_dir / "metadata.json", model_dir / "model.joblib"
        self.metadata: dict = json.loads(metadata_path.read_text(encoding="utf-8"))

        actual = hashlib.sha256(artifact_path.read_bytes()).hexdigest()
        if actual != self.metadata["artifactSha256"]:
            raise ModelIntegrityError("model.joblib does not match the SHA-256 in metadata.json; refusing to load it.")

        bundle = joblib.load(artifact_path)
        self.model = bundle["model"]
        self.context = bundle["context"]
        self.risk_cutoffs: dict = bundle["riskCutoffs"]
        self.decision_threshold: float = bundle["decisionThreshold"]
        self.redraw_supported: bool = bundle["redrawSupported"]
        self.is_calibrated: bool = bundle["isCalibrated"]
        self.contract_version: str = bundle["contractVersion"]

    @property
    def version(self) -> str:
        return self.metadata["modelVersion"]

    def predict(self, features: dict) -> dict:
        """features: the MLSpecimenFeatures contract (camelCase keys). Returns the PredictionResponse fields."""
        probability = float(self.model.predict_proba(features_frame([features], self.context))[:, 1][0])

        if probability >= self.risk_cutoffs["high"]:
            level = "High"
        elif probability >= self.risk_cutoffs["medium"]:
            level = "Medium"
        else:
            level = "Low"

        redraw = ("True" if probability >= self.decision_threshold else "False") if self.redraw_supported else "Unknown"
        return {
            "modelVersion": self.version,
            "predictionStatus": "Completed",
            "riskLevel": level,
            # A probability is only meaningful if the model is calibrated; otherwise none is returned.
            "riskProbability": round(probability, 4) if self.is_calibrated else None,
            "predictedRedrawRisk": redraw,
            "isCalibrated": self.is_calibrated,
            "message": None if self.redraw_supported else
                "Redraw yes/no flag not supported by this model version; use the risk level.",
        }
