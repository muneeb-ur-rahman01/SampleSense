"""
SampleSense - collection-time feature engineering (shared by training AND the prediction service).

The SAME function, `features_frame`, converts both training rows and API requests into model input,
so training and serving cannot drift apart.

Only information available AT COLLECTION TIME is used (agreed in dataset/README.md):
    specimen type, encounter type, nursing unit, medical service, collector, ordered tests,
    time of day, age (or censored age category) and sex.
Never used: HEMOLYSIS_INDEX (that is the measurement being predicted), draw site (97% missing),
patient race (excluded), patient/specimen/order identifiers, day of month (no seasonal meaning across months).

Derived features:
    - min_threshold / n_low_threshold: from the PUBLISHED per-test thresholds (reference data known in advance).
    - collector_prior_rate: the collector's past exceedance rate, smoothed toward the overall rate.
      During training it is computed only from EARLIER days (no look-ahead).
"""

from __future__ import annotations

import math
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
import pandas as pd
from scipy import sparse
from sklearn.base import BaseEstimator, TransformerMixin

FEATURE_SET_VERSION = "fs-v1"
TARGET_DEFINITION = (
    "Rule-derived specimen label: ThresholdExceeded if any order's HEMOLYSIS_INDEX >= its orderable's "
    "redraw threshold. NOT a verified laboratory rejection."
)

CATEGORICAL = ["specimen_type", "encounter_type", "nursing_unit", "medical_service", "age_category", "sex"]
NUMERIC = ["hour_sin", "hour_cos", "age_years", "n_orders", "log_min_threshold", "n_low_threshold",
           "collector_prior_rate", "collector_log_n"]
ORDERABLES = "orderables"
LOW_THRESHOLD = 100  # tests whose HI threshold is <= 100 are the most hemolysis-sensitive


@dataclass
class FeatureContext:
    """Reference data needed to build features. Saved inside the model artifact."""

    thresholds: dict[str, float]
    collector_stats: dict[str, tuple[int, int]] = field(default_factory=dict)  # code -> (specimens, exceeded)
    global_rate: float = 0.02
    prior_strength: float = 50.0  # pseudo-specimens used to shrink small collectors toward the global rate

    def smoothed_rate(self, n: float, positives: float) -> float:
        return (positives + self.prior_strength * self.global_rate) / (n + self.prior_strength)


# ----------------------------------------------------------------------------------------------- features
def features_frame(records: list[dict], context: FeatureContext,
                   collector_history: list[tuple[int, int]] | None = None) -> pd.DataFrame:
    """
    Convert request-shaped records (same keys as the API contract MLSpecimenFeatures) into model input.
    collector_history (training only) overrides the frozen per-collector stats with time-respecting values.
    """
    rows = []
    for i, r in enumerate(records):
        hour = _hour(r.get("collectionTime"))
        orderables = sorted({str(o).strip() for o in (r.get("orderables") or []) if str(o).strip()})
        known = [context.thresholds[o] for o in orderables if o in context.thresholds]
        if collector_history is not None:
            n, pos = collector_history[i]
        else:
            n, pos = context.collector_stats.get(r.get("collectorCode") or "", (0, 0))
        age = r.get("patientAgeYears")
        rows.append({
            "specimen_type": r.get("specimenType") or "Unknown",
            "encounter_type": r.get("encounterType") or "Unknown",
            "nursing_unit": r.get("nursingUnit") or "Unknown",
            "medical_service": r.get("medicalService") or "Unknown",
            "age_category": r.get("patientAgeCategory") or "Unknown",
            "sex": r.get("patientSex") or "Unknown",
            "hour_sin": math.sin(2 * math.pi * hour / 24) if hour is not None else np.nan,
            "hour_cos": math.cos(2 * math.pi * hour / 24) if hour is not None else np.nan,
            "age_years": float(age) if age is not None and r.get("patientAgeCategory") == "Exact" else np.nan,
            "n_orders": len(orderables),
            "log_min_threshold": math.log(min(known)) if known else np.nan,
            "n_low_threshold": sum(1 for t in known if t <= LOW_THRESHOLD),
            "collector_prior_rate": context.smoothed_rate(n, pos),
            "collector_log_n": math.log1p(n),
            ORDERABLES: orderables,
        })
    return pd.DataFrame(rows, columns=CATEGORICAL + NUMERIC + [ORDERABLES])


def _hour(value) -> float | None:
    """'HH:mm' or 'HH:mm:ss' -> fractional hour."""
    if not value:
        return None
    try:
        parts = str(value).split(":")
        return int(parts[0]) + int(parts[1]) / 60
    except (ValueError, IndexError):
        return None


class OrderablesBinarizer(BaseEstimator, TransformerMixin):
    """Multi-hot encodes the list of ordered tests. Rare tests (< min_count) are pooled into 'other'."""

    def __init__(self, min_count: int = 30):
        self.min_count = min_count

    def fit(self, X, y=None):
        counts = pd.Series([o for row in _as_lists(X) for o in row]).value_counts()
        self.vocabulary_ = sorted(counts[counts >= self.min_count].index)
        self.index_ = {name: i for i, name in enumerate(self.vocabulary_)}
        return self

    def transform(self, X):
        lists = _as_lists(X)
        rows, cols = [], []
        other = np.zeros(len(lists))
        for i, row in enumerate(lists):
            for name in row:
                if name in self.index_:
                    rows.append(i)
                    cols.append(self.index_[name])
                else:
                    other[i] += 1
        matrix = sparse.csr_matrix((np.ones(len(rows)), (rows, cols)), shape=(len(lists), len(self.vocabulary_)))
        return sparse.hstack([matrix, sparse.csr_matrix(other.reshape(-1, 1))]).toarray()

    def get_feature_names_out(self, input_features=None):
        return np.array([f"ordered__{n}" for n in self.vocabulary_] + ["ordered__other"], dtype=object)


def _as_lists(X) -> list[list[str]]:
    if isinstance(X, pd.DataFrame):
        X = X.iloc[:, 0]
    return [list(v) if v is not None else [] for v in X]


# ----------------------------------------------------------------------------------------------- training data
def load_training_data(processed_dir: Path) -> tuple[list[dict], np.ndarray, np.ndarray, pd.DataFrame]:
    """
    Builds request-shaped records + labels from the cleaned files.
    Returns (records, y, collection_day, frame). Specimens whose label is Unknown (missing HI and not exceeded)
    are excluded - their outcome under the rule is genuinely unknown.
    """
    specimens = pd.read_csv(processed_dir / "specimens_clean.csv")
    orders = pd.read_csv(processed_dir / "orders_clean.csv")
    patients = pd.read_csv(processed_dir / "patients_clean.csv")
    thresholds = pd.read_csv(processed_dir / "thresholds_clean.csv")

    merged = orders.merge(thresholds, on="ORDERABLE", how="left")
    merged["exceeded"] = merged["HEMOLYSIS_INDEX"] >= merged["HI_REDRAW_THRESHOLD"]
    merged["unknown"] = merged["HEMOLYSIS_INDEX"].isna() | merged["HI_REDRAW_THRESHOLD"].isna()
    per_specimen = merged.groupby("SPECIMEN_ID").agg(
        exceeded=("exceeded", "any"), unknown=("unknown", "any"), orderables=("ORDERABLE", list))

    frame = (specimens.merge(patients, on="PATIENT_ID", how="left")
                      .merge(per_specimen, left_on="SPECIMEN_ID", right_index=True, how="inner"))
    # Same rule as the application: exceeded wins; otherwise any unknown order => Unknown (excluded).
    frame = frame[frame["exceeded"] | ~frame["unknown"]].copy()
    frame = frame.sort_values(["COLLECTION_DAY", "COLLECTION_TIME", "SPECIMEN_ID"]).reset_index(drop=True)

    records = [{
        "specimenType": r.SPECIMEN_TYPE,
        "encounterType": r.ENCOUNTER_TYPE,
        "nursingUnit": r.NURSING_UNIT,
        "medicalService": r.MEDICAL_SERVICE,
        "collectorCode": r.COLLECTOR_ID if isinstance(r.COLLECTOR_ID, str) else None,
        "orderables": r.orderables,
        "collectionDayOfMonth": int(r.COLLECTION_DAY),
        "collectionTime": str(r.COLLECTION_TIME)[:5],
        "patientAgeYears": None if pd.isna(r.PATIENT_AGE_YEARS) else int(r.PATIENT_AGE_YEARS),
        "patientAgeCategory": r.PATIENT_AGE_CATEGORY,
        "patientSex": r.PATIENT_SEX,
    } for r in frame.itertuples(index=False)]

    return records, frame["exceeded"].to_numpy(dtype=int), frame["COLLECTION_DAY"].to_numpy(dtype=int), frame


def thresholds_from(processed_dir: Path) -> dict[str, float]:
    t = pd.read_csv(processed_dir / "thresholds_clean.csv")
    return dict(zip(t["ORDERABLE"], t["HI_REDRAW_THRESHOLD"].astype(float)))


def collector_history_by_day(records: list[dict], y: np.ndarray, days: np.ndarray) -> list[tuple[int, int]]:
    """
    For each specimen, the collector's (specimens, exceeded) counts from STRICTLY EARLIER days only.
    This is what would have been known when the specimen was collected.
    """
    df = pd.DataFrame({"collector": [r["collectorCode"] or "" for r in records], "day": days, "y": y})
    daily = df[df["collector"] != ""].groupby(["collector", "day"]).agg(n=("y", "size"), pos=("y", "sum")).reset_index()
    daily = daily.sort_values(["collector", "day"])
    daily["prior_n"] = daily.groupby("collector")["n"].cumsum() - daily["n"]
    daily["prior_pos"] = daily.groupby("collector")["pos"].cumsum() - daily["pos"]
    lookup = {(c, d): (int(n), int(p)) for c, d, n, p in daily[["collector", "day", "prior_n", "prior_pos"]].itertuples(index=False)}
    return [lookup.get((c, d), (0, 0)) if c else (0, 0) for c, d in zip(df["collector"], df["day"])]


def collector_stats_all(records: list[dict], y: np.ndarray) -> dict[str, tuple[int, int]]:
    """Frozen per-collector counts over all labelled data, used by the deployed service."""
    df = pd.DataFrame({"collector": [r["collectorCode"] for r in records], "y": y}).dropna()
    grouped = df.groupby("collector")["y"].agg(["size", "sum"])
    return {code: (int(n), int(p)) for code, (n, p) in grouped.iterrows()}
