from __future__ import annotations

import secrets

from fastapi import APIRouter, Depends, Header, HTTPException, Request, status

from app.schemas.prediction_schema import ModelInfoResponse, PredictionRequest, PredictionResponse
from app.services.prediction_service import prediction_service


def require_api_key(request: Request, x_api_key: str | None = Header(default=None)) -> None:
    """Only the ASP.NET Core backend holds the key; browsers never call this service."""
    settings = request.app.state.settings
    if not settings.require_api_key:
        return
    if not settings.api_key:
        raise HTTPException(status.HTTP_503_SERVICE_UNAVAILABLE, "Service API key is not configured.")
    if not x_api_key or not secrets.compare_digest(x_api_key, settings.api_key):
        raise HTTPException(status.HTTP_401_UNAUTHORIZED, "Invalid or missing API key.")


router = APIRouter(dependencies=[Depends(require_api_key)])


def _predictor():
    if prediction_service.predictor is None:
        raise HTTPException(status.HTTP_503_SERVICE_UNAVAILABLE, prediction_service.load_error or "Model not loaded.")
    return prediction_service.predictor


@router.get("/model-info", response_model=ModelInfoResponse)
def model_info() -> dict:
    meta = _predictor().metadata
    return {
        "modelVersion": meta["modelVersion"],
        "algorithm": meta["algorithm"],
        "targetDefinition": meta["targetDefinition"],
        "featureSetVersion": meta["featureSetVersion"],
        "isCalibrated": meta["isCalibrated"],
        "trainedAt": meta["trainedAt"],
        "metrics": meta["metrics"],
        "artifactSha256": meta["artifactSha256"],
        "notes": meta.get("notes"),
    }


@router.post("/predict", response_model=PredictionResponse)
def predict(request: PredictionRequest) -> dict:
    predictor = _predictor()
    if request.contract_version != predictor.contract_version:
        raise HTTPException(status.HTTP_422_UNPROCESSABLE_CONTENT, f"Unsupported contract version {request.contract_version}.")
    return predictor.predict(request.features.model_dump(by_alias=True))
