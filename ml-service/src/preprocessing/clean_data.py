"""
SampleSense - Step 5: Data cleaning (raw Kaggle CSVs -> dataset/processed).

Applies the cleaning rules agreed in dataset/README.md. Raw files are never modified.
The processed files are the single source for both the database import (ASP.NET Core)
and the ML pipeline, so both use exactly the same cleaning.

Outputs (dataset/processed/):
    patients_clean.csv        one row per patient   (PATIENT_ID, PATIENT_SEX)
    specimens_clean.csv       one row per specimen  (collection context, age, conflict flags)
    orders_clean.csv          one row per order     (ORDER_ID, SPECIMEN_ID, ORDERABLE, HEMOLYSIS_INDEX, ...)
    thresholds_clean.csv      baseline HI threshold per orderable
    redraw_costs_clean.csv    baseline redraw cost per encounter type
    cleaning_report.json      counts, rules applied and SHA-256 of every raw input file

NOT produced here (deliberately):
    - PATIENT_RACE            excluded (fairness / minimum necessary data)
    - Hemolysis status        derived by the application's single rule implementation (HI >= threshold)

Usage (from the project root):
    .venv\\Scripts\\python.exe ml-service\\src\\preprocessing\\clean_data.py
"""

from __future__ import annotations

import argparse
import hashlib
import json
from datetime import datetime, timezone
from pathlib import Path

import pandas as pd

RAW_MAIN = "hemolysis_index_results.csv"
RAW_THRESHOLDS = "redraw_thresholds.csv"
RAW_COSTS = "redraw_costs.csv"

# Columns that describe the collection event and must be single-valued per specimen.
SPECIMEN_FIELDS = ["PATIENT_ID", "COLLECTOR_ID", "SPECIMEN_TYPE", "DRAW_SITE", "NURSING_UNIT",
                   "ENCOUNTER_TYPE", "MEDICAL_SERVICE", "PATIENT_AGE", "COLLECTION_DAY", "COLLECTION_TIME"]

# A null in one copy and a value in another is "missing data", not a conflict.
NULL_TOLERANT_FIELDS = {"COLLECTOR_ID", "DRAW_SITE"}

VALID_SEX = {"Male", "Female", "Unknown"}


# --------------------------------------------------------------------------------------
# Helpers
# --------------------------------------------------------------------------------------
def sha256_of(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as handle:
        for chunk in iter(lambda: handle.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def strip_text(df: pd.DataFrame) -> pd.DataFrame:
    """Trim whitespace in text columns; empty strings become missing."""
    df = df.copy()
    for column in df.columns:
        if pd.api.types.is_string_dtype(df[column]) or df[column].dtype == object:
            df[column] = df[column].str.strip().replace("", pd.NA)
    return df


def parse_age(value) -> tuple[int | None, str]:
    """Raw PATIENT_AGE -> (years, category). Censored values are kept as categories, never invented."""
    if pd.isna(value):
        return None, "Unknown"
    text = str(value).strip()
    if text == "<18":
        return None, "Under18"
    if text == ">89":
        return None, "Over89"
    if text.isdigit() and 0 <= int(text) <= 120:
        return int(text), "Exact"
    return None, "Unknown"


def group_mode(df: pd.DataFrame, key: str, column: str) -> pd.DataFrame:
    """
    Most frequent non-null value of `column` per `key` (ties -> first occurrence), plus the
    number of distinct non-null values. Returns columns [key, column, column + '_DISTINCT'].
    """
    values = df[[key, column]].dropna().copy()
    values["_order"] = range(len(values))
    counts = (values.groupby([key, column], sort=False)
                    .agg(n=("_order", "size"), first=("_order", "min"))
                    .reset_index()
                    .sort_values([key, "n", "first"], ascending=[True, False, True]))
    mode = counts.drop_duplicates(key)[[key, column]]
    distinct = counts.groupby(key).size().rename(f"{column}_DISTINCT").reset_index()
    return mode.merge(distinct, on=key, how="left")


# --------------------------------------------------------------------------------------
# Cleaning steps
# --------------------------------------------------------------------------------------
def remove_exact_duplicates(df: pd.DataFrame) -> tuple[pd.DataFrame, int]:
    before = len(df)
    df = df.drop_duplicates().reset_index(drop=True)
    return df, before - len(df)


def resolve_duplicate_orders(df: pd.DataFrame) -> tuple[pd.DataFrame, int, int]:
    """
    One row per ORDER_ID. Prefer the copy with a COLLECTOR_ID, then the one with a DRAW_SITE,
    then the first occurrence. Flag the order when copies disagree on any other field
    (a null in a null-tolerant field is not a disagreement).
    Returns (orders, duplicate_rows_removed, conflicting_orders).
    """
    df = df.copy()
    df["_row"] = range(len(df))

    duplicated = df[df["ORDER_ID"].duplicated(keep=False)]
    compare = [c for c in df.columns if c not in {"ORDER_ID", "_row"}]
    conflicts = set()
    for column in compare:
        dropna = column in NULL_TOLERANT_FIELDS
        varying = duplicated.groupby("ORDER_ID")[column].nunique(dropna=dropna) > 1
        conflicts.update(varying[varying].index)

    df = (df.assign(_no_collector=df["COLLECTOR_ID"].isna(), _no_site=df["DRAW_SITE"].isna())
            .sort_values(["ORDER_ID", "_no_collector", "_no_site", "_row"])
            .drop_duplicates("ORDER_ID", keep="first")
            .sort_values("_row")
            .drop(columns=["_no_collector", "_no_site", "_row"])
            .reset_index(drop=True))
    removed = len(duplicated) - duplicated["ORDER_ID"].nunique()
    df["ORDER_HAS_SOURCE_CONFLICT"] = df["ORDER_ID"].isin(conflicts)
    return df, removed, len(conflicts)


def build_specimens(orders: pd.DataFrame) -> pd.DataFrame:
    """One row per specimen: the most frequent value of each collection field, with conflict flags."""
    specimens = orders[["SPECIMEN_ID"]].drop_duplicates().reset_index(drop=True)
    conflict_fields = pd.Series([[] for _ in range(len(specimens))], index=specimens["SPECIMEN_ID"])

    for column in SPECIMEN_FIELDS:
        mode = group_mode(orders, "SPECIMEN_ID", column)
        specimens = specimens.merge(mode, on="SPECIMEN_ID", how="left")
        multi = specimens.loc[specimens[f"{column}_DISTINCT"] > 1, "SPECIMEN_ID"]
        for specimen_id in multi:
            conflict_fields[specimen_id].append(column)
        specimens = specimens.drop(columns=f"{column}_DISTINCT")

    ages = specimens["PATIENT_AGE"].map(parse_age)
    specimens["PATIENT_AGE_YEARS"] = ages.map(lambda a: a[0]).astype("Int64")
    specimens["PATIENT_AGE_CATEGORY"] = ages.map(lambda a: a[1])
    specimens = specimens.drop(columns="PATIENT_AGE")
    specimens["COLLECTION_DAY"] = specimens["COLLECTION_DAY"].astype("Int64")

    # A specimen is also flagged if any of its orders was flagged during de-duplication.
    order_conflict = orders.groupby("SPECIMEN_ID")["ORDER_HAS_SOURCE_CONFLICT"].any()
    specimens["CONFLICT_FIELDS"] = specimens["SPECIMEN_ID"].map(lambda s: ";".join(conflict_fields[s]))
    specimens["HAS_SOURCE_CONFLICT"] = (specimens["CONFLICT_FIELDS"] != "") | \
        specimens["SPECIMEN_ID"].map(order_conflict).fillna(False).astype(bool)
    return specimens


def build_patients(orders: pd.DataFrame) -> pd.DataFrame:
    sex = group_mode(orders, "PATIENT_ID", "PATIENT_SEX")
    if (sex["PATIENT_SEX_DISTINCT"] > 1).any():
        raise ValueError("A patient has more than one recorded sex; resolve before importing.")
    patients = orders[["PATIENT_ID"]].drop_duplicates().merge(sex[["PATIENT_ID", "PATIENT_SEX"]], on="PATIENT_ID", how="left")
    patients["PATIENT_SEX"] = patients["PATIENT_SEX"].where(patients["PATIENT_SEX"].isin(VALID_SEX), "Unknown")
    return patients.reset_index(drop=True)


def validate(orders, specimens, patients, thresholds, costs) -> None:
    """Fail loudly instead of producing a file the importer would reject."""
    assert orders["ORDER_ID"].is_unique, "ORDER_ID must be unique after cleaning"
    assert specimens["SPECIMEN_ID"].is_unique, "SPECIMEN_ID must be unique"
    assert patients["PATIENT_ID"].is_unique, "PATIENT_ID must be unique"
    assert thresholds["ORDERABLE"].is_unique, "Thresholds must have one row per ORDERABLE"
    assert costs["ENCOUNTER_TYPE"].is_unique, "Costs must have one row per ENCOUNTER_TYPE"
    missing_threshold = set(orders["ORDERABLE"]) - set(thresholds["ORDERABLE"])
    assert not missing_threshold, f"Orderables without threshold: {sorted(missing_threshold)}"
    missing_cost = set(specimens["ENCOUNTER_TYPE"]) - set(costs["ENCOUNTER_TYPE"])
    assert not missing_cost, f"Encounter types without cost: {sorted(missing_cost)}"
    for column in ["PATIENT_ID", "SPECIMEN_TYPE", "NURSING_UNIT", "ENCOUNTER_TYPE", "MEDICAL_SERVICE",
                   "COLLECTION_DAY", "COLLECTION_TIME"]:
        assert specimens[column].notna().all(), f"specimens.{column} must not be missing"
    assert specimens["COLLECTION_DAY"].between(1, 31).all(), "COLLECTION_DAY must be 1-31"
    assert (orders["HEMOLYSIS_INDEX"].dropna() >= 0).all(), "HEMOLYSIS_INDEX must be >= 0"


# --------------------------------------------------------------------------------------
# Pipeline
# --------------------------------------------------------------------------------------
def run(raw_dir: Path, out_dir: Path) -> dict:
    raw = strip_text(pd.read_csv(raw_dir / RAW_MAIN))
    thresholds = strip_text(pd.read_csv(raw_dir / RAW_THRESHOLDS))
    costs = strip_text(pd.read_csv(raw_dir / RAW_COSTS))
    rows_read = len(raw)

    data = raw.drop(columns=["PATIENT_RACE"])  # excluded by agreement
    data, exact_removed = remove_exact_duplicates(data)
    orders_full, order_dups_removed, order_conflicts = resolve_duplicate_orders(data)

    specimens = build_specimens(orders_full)
    patients = build_patients(orders_full)
    orders = orders_full[["ORDER_ID", "SPECIMEN_ID", "ORDERABLE", "HEMOLYSIS_INDEX", "ORDER_HAS_SOURCE_CONFLICT"]] \
        .rename(columns={"ORDER_HAS_SOURCE_CONFLICT": "HAS_SOURCE_CONFLICT"})

    validate(orders, specimens, patients, thresholds, costs)

    out_dir.mkdir(parents=True, exist_ok=True)
    outputs = {
        "patients_clean.csv": patients,
        "specimens_clean.csv": specimens,
        "orders_clean.csv": orders,
        "thresholds_clean.csv": thresholds,
        "redraw_costs_clean.csv": costs,
    }
    for name, frame in outputs.items():
        frame.to_csv(out_dir / name, index=False)

    report = {
        "generatedAtUtc": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "rawFiles": {name: sha256_of(raw_dir / name) for name in [RAW_MAIN, RAW_THRESHOLDS, RAW_COSTS]},
        "processedFiles": {name: sha256_of(out_dir / name) for name in outputs},
        "counts": {
            "rowsRead": rows_read,
            "exactDuplicatesRemoved": exact_removed,
            "orderDuplicateRowsRemoved": order_dups_removed,
            "ordersWithSourceConflict": order_conflicts,
            "orders": len(orders),
            "specimens": len(specimens),
            "specimensWithSourceConflict": int(specimens["HAS_SOURCE_CONFLICT"].sum()),
            "patients": len(patients),
            "ordersMissingHemolysisIndex": int(orders["HEMOLYSIS_INDEX"].isna().sum()),
            "specimensMissingCollector": int(specimens["COLLECTOR_ID"].isna().sum()),
            "ageCategories": specimens["PATIENT_AGE_CATEGORY"].value_counts().to_dict(),
        },
        "rules": [
            "Exact duplicate rows removed.",
            "Duplicate ORDER_ID: keep copy with COLLECTOR_ID, then DRAW_SITE, then first occurrence.",
            "Copies disagreeing on any field (null vs value in COLLECTOR_ID/DRAW_SITE excepted) -> order flagged.",
            "Specimen fields = most frequent non-null value across its orders; >1 distinct value -> specimen flagged.",
            "PATIENT_AGE '<18' / '>89' kept as categories Under18 / Over89; no numeric value invented.",
            "PATIENT_RACE excluded.",
            "Hemolysis status NOT computed here; derived by the application rule HI >= threshold.",
        ],
    }
    (out_dir / "cleaning_report.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description="SampleSense data cleaning")
    parser.add_argument("--raw-dir", default="dataset/raw")
    parser.add_argument("--out-dir", default="dataset/processed")
    args = parser.parse_args()

    report = run(Path(args.raw_dir), Path(args.out_dir))
    print(json.dumps(report["counts"], indent=2))


if __name__ == "__main__":
    main()
