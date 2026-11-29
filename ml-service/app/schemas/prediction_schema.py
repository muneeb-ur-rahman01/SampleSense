"""
API contract (version v1) shared with ASP.NET Core (SampleSense.Application/DTOs/Prediction/MLContracts.cs).

extra="forbid": unknown fields are rejected. A client cannot send post-collection data such as a hemolysis index,
or identifiers - the request is refused with HTTP 422.
"""

from __future__ import annotations

from datetime import datetime
from typing import Annotated, Any, Literal

from pydantic import BaseModel, ConfigDict, Field, StringConstraints
from pydantic.alias_generators import to_camel


class CamelModel(BaseModel):
    model_config = ConfigDict(alias_generator=to_camel, populate_by_name=True, extra="forbid")


class SpecimenFeatures(CamelModel):
    specimen_type: str = Field(min_length=1, max_length=20)
    encounter_type: str = Field(min_length=1, max_length=50)
    nursing_unit: str = Field(min_length=1, max_length=50)
    medical_service: str = Field(min_length=1, max_length=100)
    collector_code: str | None = Field(default=None, max_length=50)
    orderables: list[Annotated[str, StringConstraints(min_length=1, max_length=100)]] = Field(min_length=1, max_length=50)
    collection_day_of_month: int = Field(ge=1, le=31)
    collection_time: str = Field(pattern=r"^([01]\d|2[0-3]):[0-5]\d$")
    patient_age_years: int | None = Field(default=None, ge=0, le=120)
    patient_age_category: Literal["Exact", "Under18", "Over89", "Unknown"]
    patient_sex: Literal["Male", "Female", "Unknown"]


class PredictionRequest(CamelModel):
    contract_version: Literal["v1"]
    features: SpecimenFeatures


class PredictionResponse(CamelModel):
    model_version: str
    prediction_status: Literal["Completed"]
    risk_level: Literal["Low", "Medium", "High"]
    risk_probability: float | None
    predicted_redraw_risk: Literal["True", "False", "Unknown"]
    is_calibrated: bool
    message: str | None = None


class ModelInfoResponse(CamelModel):
    model_version: str
    algorithm: str
    target_definition: str
    feature_set_version: str
    is_calibrated: bool
    trained_at: datetime
    metrics: dict[str, Any]
    artifact_sha256: str
    notes: str | None = None


class HealthResponse(CamelModel):
    status: Literal["ok", "degraded"]
    model_loaded: bool
    model_version: str | None = None
    detail: str | None = None
