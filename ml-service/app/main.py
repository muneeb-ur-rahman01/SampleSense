"""
SampleSense ML prediction service (FastAPI).

Run (from ml-service/):
    set SAMPLESENSE_ML_API_KEY=<same value as MLService:ApiKey in the ASP.NET Core user-secrets>
    ..\\.venv\\Scripts\\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 8000

Endpoints:
    GET  /health      - no key required; reports whether a verified model is loaded
    GET  /model-info  - model version, target definition and evaluation metrics (API key)
    POST /predict     - collection-time hemolysis risk for one specimen (API key)
"""

from __future__ import annotations

import logging
from contextlib import asynccontextmanager

from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse

from app.core.config import Settings
from app.api.prediction_routes import router
from app.schemas.prediction_schema import HealthResponse
from app.services.prediction_service import prediction_service

logging.basicConfig(level=logging.INFO, format="%(asctime)s %(levelname)s %(name)s: %(message)s")


@asynccontextmanager
async def lifespan(app: FastAPI):
    app.state.settings = Settings.from_env()
    if app.state.settings.require_api_key and not app.state.settings.api_key:
        logging.getLogger("samplesense.ml").warning("SAMPLESENSE_ML_API_KEY is not set: protected endpoints will return 503.")
    prediction_service.load(app.state.settings)
    yield


_startup_settings = Settings.from_env()

app = FastAPI(
    title="SampleSense ML Service",
    docs_url="/docs" if _startup_settings.enable_docs else None,
    redoc_url=None,
    openapi_url="/openapi.json" if _startup_settings.enable_docs else None,
    version="1.0.0",
    description="Collection-time hemolysis risk. Called only by the SampleSense ASP.NET Core API.",
    lifespan=lifespan,
)
app.include_router(router)


@app.middleware("http")
async def limit_body_and_set_headers(request: Request, call_next):
    """Prediction requests are small JSON documents; anything larger is refused before parsing."""
    length = request.headers.get("content-length")
    if length is not None and (not length.isdigit() or int(length) > _startup_settings.max_body_bytes):
        return JSONResponse({"detail": "Request body is too large."}, status_code=413)
    response = await call_next(request)
    response.headers["X-Content-Type-Options"] = "nosniff"
    response.headers["Cache-Control"] = "no-store"
    return response


@app.get("/health", response_model=HealthResponse)
def health() -> dict:
    predictor = prediction_service.predictor
    return {
        "status": "ok" if predictor else "degraded",
        "modelLoaded": predictor is not None,
        "modelVersion": predictor.version if predictor else None,
        "detail": prediction_service.load_error,
    }
