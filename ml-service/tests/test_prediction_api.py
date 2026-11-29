"""Tests the FastAPI service with the trained model in ml-service/models (run train_model.py first)."""

import json
import shutil
from pathlib import Path

import pytest
from fastapi.testclient import TestClient

MODEL_DIR = Path(__file__).resolve().parents[1] / "models"
KEY = "test-key-123"

pytestmark = pytest.mark.skipif(not (MODEL_DIR / "model.joblib").exists(), reason="Train the model first.")

FEATURES = {"specimenType": "Blood", "encounterType": "Emergency", "nursingUnit": "UNIT_145", "medicalService": "Neuro Medicine",
            "collectorCode": "COLLECTOR_2490", "orderables": ["Comp Met Plas", "Thyroid Cascade"], "collectionDayOfMonth": 27,
            "collectionTime": "22:55", "patientAgeYears": 58, "patientAgeCategory": "Exact", "patientSex": "Male"}


def client(monkeypatch, model_dir: Path = MODEL_DIR) -> TestClient:
    monkeypatch.setenv("SAMPLESENSE_ML_API_KEY", KEY)
    monkeypatch.setenv("SAMPLESENSE_ML_MODEL_DIR", str(model_dir))
    monkeypatch.setenv("SAMPLESENSE_ML_REQUIRE_API_KEY", "true")
    from app.main import app
    return TestClient(app)


def test_health_and_model_info(monkeypatch):
    with client(monkeypatch) as c:
        health = c.get("/health").json()
        assert health["status"] == "ok" and health["modelLoaded"]
        info = c.get("/model-info", headers={"X-API-Key": KEY}).json()
        assert info["modelVersion"] == health["modelVersion"]
        assert "not a verified laboratory rejection" in info["targetDefinition"].lower()
        assert len(info["artifactSha256"]) == 64


def test_api_key_is_required(monkeypatch):
    with client(monkeypatch) as c:
        body = {"contractVersion": "v1", "features": FEATURES}
        assert c.post("/predict", json=body).status_code == 401
        assert c.post("/predict", json=body, headers={"X-API-Key": "wrong"}).status_code == 401


def test_prediction_matches_contract(monkeypatch):
    with client(monkeypatch) as c:
        r = c.post("/predict", json={"contractVersion": "v1", "features": FEATURES}, headers={"X-API-Key": KEY})
        assert r.status_code == 200
        body = r.json()
        assert body["predictionStatus"] == "Completed"
        assert body["riskLevel"] in {"Low", "Medium", "High"}
        assert body["predictedRedrawRisk"] in {"True", "False", "Unknown"}
        if body["isCalibrated"]:
            assert 0 <= body["riskProbability"] <= 1
        else:
            assert body["riskProbability"] is None


def test_post_collection_data_is_rejected(monkeypatch):
    with client(monkeypatch) as c:
        leaky = {**FEATURES, "hemolysisIndex": 312}
        r = c.post("/predict", json={"contractVersion": "v1", "features": leaky}, headers={"X-API-Key": KEY})
        assert r.status_code == 422


def test_invalid_contract_and_values_are_rejected(monkeypatch):
    with client(monkeypatch) as c:
        headers = {"X-API-Key": KEY}
        assert c.post("/predict", json={"contractVersion": "v2", "features": FEATURES}, headers=headers).status_code == 422
        assert c.post("/predict", json={"contractVersion": "v1", "features": {**FEATURES, "collectionTime": "25:00"}}, headers=headers).status_code == 422
        assert c.post("/predict", json={"contractVersion": "v1", "features": {**FEATURES, "orderables": []}}, headers=headers).status_code == 422


def test_tampered_model_is_refused(monkeypatch, tmp_path):
    shutil.copy(MODEL_DIR / "model.joblib", tmp_path / "model.joblib")
    metadata = json.loads((MODEL_DIR / "metadata.json").read_text())
    metadata["artifactSha256"] = "0" * 64
    (tmp_path / "metadata.json").write_text(json.dumps(metadata))

    with client(monkeypatch, tmp_path) as c:
        assert c.get("/health").json()["modelLoaded"] is False
        r = c.post("/predict", json={"contractVersion": "v1", "features": FEATURES}, headers={"X-API-Key": KEY})
        assert r.status_code == 503  # the backend records this as ServiceUnavailable - nothing is fabricated


def test_internal_api_docs_are_not_published(monkeypatch):
    with client(monkeypatch) as c:
        for path in ("/docs", "/redoc", "/openapi.json"):
            assert c.get(path).status_code == 404


def test_oversized_and_malformed_inputs_are_rejected(monkeypatch):
    with client(monkeypatch) as c:
        headers = {"X-API-Key": KEY}
        huge = {"contractVersion": "v1", "features": {**FEATURES, "orderables": ["x" * 70_000]}}
        assert c.post("/predict", json=huge, headers=headers).status_code == 413
        long_name = {"contractVersion": "v1", "features": {**FEATURES, "orderables": ["x" * 101]}}
        assert c.post("/predict", json=long_name, headers=headers).status_code == 422
        r = c.post("/predict", json={"contractVersion": "v1", "features": FEATURES}, headers=headers)
        assert r.headers["x-content-type-options"] == "nosniff"
