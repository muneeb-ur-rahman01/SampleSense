"""Holds the loaded model. If loading fails the service still starts, reports 'degraded' and answers 503."""

from __future__ import annotations

import logging

from app.core.config import Settings
from inference.predict import Predictor

logger = logging.getLogger("samplesense.ml")


class PredictionService:
    def __init__(self) -> None:
        self.predictor: Predictor | None = None
        self.load_error: str | None = None

    def load(self, settings: Settings) -> None:
        try:
            self.predictor = Predictor(settings.model_dir)
            self.load_error = None
            logger.info("Loaded model %s from %s", self.predictor.version, settings.model_dir)
        except Exception as exc:  # noqa: BLE001 - any failure must leave the service in a safe, degraded state
            self.predictor = None
            self.load_error = f"Model could not be loaded: {exc}"
            logger.exception("Model loading failed")


prediction_service = PredictionService()
