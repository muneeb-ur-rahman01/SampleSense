"""
SampleSense - Step 1: Dataset inspection and target validation (READ-ONLY).

Purpose:
    Checks whether the Kaggle hemolysis dataset can support the intended
    prediction objective, and reports data-quality issues that must be
    handled before database design and ML work.

This script never modifies the raw CSV files.

Usage (from the project root):
    .venv\\Scripts\\python.exe ml-service\\src\\data\\dataset_inspection.py
    .venv\\Scripts\\python.exe ml-service\\src\\data\\dataset_inspection.py --data-dir dataset\\raw
"""

import argparse
from pathlib import Path

import numpy as np
import pandas as pd

MAIN_FILE = "hemolysis_index_results.csv"
THRESHOLD_FILE = "redraw_thresholds.csv"
COST_FILE = "redraw_costs.csv"
TRAIN_FILE = "train.csv"
TEST_FILE = "test.csv"
SAMPLE_FILE = "sample_solution.csv"


def section(title: str) -> None:
    print("\n" + "=" * 80)
    print(title)
    print("=" * 80)


def load(data_dir: Path) -> dict[str, pd.DataFrame]:
    """Load every CSV that exists; report the ones that are missing."""
    frames = {}
    for name in [MAIN_FILE, THRESHOLD_FILE, COST_FILE, TRAIN_FILE, TEST_FILE, SAMPLE_FILE]:
        path = data_dir / name
        if path.exists():
            frames[name] = pd.read_csv(path)
        else:
            print(f"WARNING: file not found: {path}")
    return frames


def check_reference_tables(h, th, costs) -> None:
    section("1. Reference tables (thresholds and costs)")
    print("Threshold rows:", len(th), "| duplicate ORDERABLE:", th["ORDERABLE"].duplicated().sum())
    missing = sorted(set(h["ORDERABLE"]) - set(th["ORDERABLE"]))
    print("ORDERABLEs in main data with no threshold:", missing or "none")
    print("Threshold orderables never used in main data:",
          len(set(th["ORDERABLE"]) - set(h["ORDERABLE"])))
    print("\nRedraw costs per encounter type:")
    print(costs.to_string(index=False))
    missing_enc = sorted(set(h["ENCOUNTER_TYPE"]) - set(costs["ENCOUNTER_TYPE"]))
    print("ENCOUNTER_TYPEs with no cost:", missing_enc or "none")


def check_value_domains(h) -> None:
    section("2. Value domains and encoding issues")
    age_numeric = pd.to_numeric(h["PATIENT_AGE"], errors="coerce")
    print("Non-numeric PATIENT_AGE values:",
          h.loc[age_numeric.isna(), "PATIENT_AGE"].value_counts().to_dict())
    for col in ["PATIENT_SEX", "PATIENT_RACE", "SPECIMEN_TYPE", "ENCOUNTER_TYPE"]:
        print(f"\n{col}:", h[col].value_counts(dropna=False).to_dict())
    print("\nCOLLECTION_DAY range:", h["COLLECTION_DAY"].min(), "-", h["COLLECTION_DAY"].max(),
          "(day of month only - no month/year)")
    print("HEMOLYSIS_INDEX == 0 rows:", int((h["HEMOLYSIS_INDEX"] == 0).sum()))
    print("HEMOLYSIS_INDEX describe:\n", h["HEMOLYSIS_INDEX"].describe().round(2).to_string())


def check_missing(h) -> None:
    section("3. Missing values (main dataset)")
    miss = h.isna().sum()
    pct = (miss / len(h) * 100).round(2)
    print(pd.DataFrame({"missing": miss, "percent": pct})[miss > 0].to_string())


def check_duplicates_and_keys(h) -> None:
    section("4. Duplicates and key integrity")
    print("Total rows:", len(h))
    print("Exact duplicate rows:", int(h.duplicated().sum()))
    print("Unique ORDER_ID:", h["ORDER_ID"].nunique(), "| Unique SPECIMEN_ID:", h["SPECIMEN_ID"].nunique(),
          "| Unique PATIENT_ID:", h["PATIENT_ID"].nunique(), "| Unique COLLECTOR_ID:", h["COLLECTOR_ID"].nunique())

    dup = h[h["ORDER_ID"].duplicated(keep=False)]
    groups = dup.groupby("ORDER_ID")
    null_vs_value = groups["COLLECTOR_ID"].apply(lambda v: v.isna().any() and v.notna().any()).sum()
    print(f"\nORDER_IDs appearing more than once: {dup['ORDER_ID'].nunique()} ({len(dup)} rows)")
    print("  ...of which one copy has COLLECTOR_ID and another copy has it NULL:", int(null_vs_value))
    varying = (groups.nunique() > 1).sum()
    print("  Columns that differ inside a duplicated ORDER_ID:", varying[varying > 0].to_dict())

    per_spec = h.groupby("SPECIMEN_ID")
    print("\nOrders per specimen:", per_spec.size().describe().round(2).to_dict())
    print("Specimens linked to >1 patient:", int((per_spec["PATIENT_ID"].nunique() > 1).sum()))
    print("Specimens with >1 non-null COLLECTOR_ID:", int((per_spec["COLLECTOR_ID"].nunique() > 1).sum()))
    hi_var = per_spec["HEMOLYSIS_INDEX"].nunique() > 1
    print("Specimens with >1 distinct HEMOLYSIS_INDEX:", int(hi_var.sum()),
          "(HI is reported per order, not once per specimen)")


def check_derived_flag(h, th, costs) -> pd.DataFrame:
    section("5. Rule-derived hemolysis flag (NOT a laboratory rejection)")
    m = h.merge(th, on="ORDERABLE", how="left").merge(costs, on="ENCOUNTER_TYPE", how="left")
    m["THRESHOLD_EXCEEDED"] = np.where(
        m["HEMOLYSIS_INDEX"].isna(), np.nan,
        (m["HEMOLYSIS_INDEX"] >= m["HI_REDRAW_THRESHOLD"]).astype(float))

    known = m["THRESHOLD_EXCEEDED"].notna()
    print("Order-level rows with known HI:", int(known.sum()))
    print("Order-level ThresholdExceeded rate: {:.3%}".format(m.loc[known, "THRESHOLD_EXCEEDED"].mean()))
    spec = m[known].groupby("SPECIMEN_ID")["THRESHOLD_EXCEEDED"].max()
    print("Specimen-level ThresholdExceeded rate (any order exceeded): {:.3%} ({} of {})".format(
        spec.mean(), int(spec.sum()), len(spec)))
    print("NOTE: '>=' vs '>' comparison changes the rate only marginally; the rule must be agreed.")
    print("\nThresholdExceeded rate by ENCOUNTER_TYPE (order level):")
    print(m[known].groupby("ENCOUNTER_TYPE")["THRESHOLD_EXCEEDED"].mean().map("{:.3%}".format).to_string())
    return m


def check_collector_target(m, tr, te, ss) -> None:
    section("6. train.csv / test.csv - collector-level target (RELEVANCE)")
    print("train shape:", tr.shape, "| test shape:", te.shape)
    print("Train/test collector overlap:", len(set(tr["COLLECTOR_ID"]) & set(te["COLLECTOR_ID"])))
    collectors = set(m["COLLECTOR_ID"].dropna())
    print("Train collectors present in main data: {:.1%}".format(tr["COLLECTOR_ID"].isin(collectors).mean()))
    print("Test collectors present in main data:  {:.1%}".format(te["COLLECTOR_ID"].isin(collectors).mean()))
    print("RELEVANCE == 0 share: {:.1%}".format((tr["RELEVANCE"] == 0).mean()))
    if ss is not None:
        print("sample_solution.csv identical to test.csv:", te.equals(ss),
              "(contains no answers / no RELEVANCE column)")

    # Try to reconstruct RELEVANCE from the provided rows (sum of cost of exceeded specimens / 1000).
    exceeded = m[m["THRESHOLD_EXCEEDED"] == 1].drop_duplicates(["COLLECTOR_ID", "SPECIMEN_ID"])
    rebuilt = exceeded.groupby("COLLECTOR_ID")["REDRAW_COST"].sum() / 1000
    n_exceeded = exceeded.groupby("COLLECTOR_ID")["SPECIMEN_ID"].nunique()
    t = tr.set_index("COLLECTOR_ID")
    t["REBUILT"] = rebuilt.reindex(t.index).fillna(0)
    t["N_EXCEEDED"] = n_exceeded.reindex(t.index).fillna(0)
    print("\nReconstruction attempt: RELEVANCE ~ sum(redraw cost of exceeded specimens)/1000")
    print("  Exact match share: {:.1%}".format(np.isclose(t["REBUILT"], t["RELEVANCE"], atol=1e-4).mean()))
    print("  Collectors with RELEVANCE > 0 but ZERO exceedances in provided data:",
          int(((t["RELEVANCE"] > 0) & (t["N_EXCEEDED"] == 0)).sum()))
    print("  Collectors with RELEVANCE = 0 but exceedances in provided data:",
          int(((t["RELEVANCE"] == 0) & (t["N_EXCEEDED"] > 0)).sum()))
    print("  -> RELEVANCE is cost-scaled (values like 0.35715 = 357.15/1000) but is computed from")
    print("     data NOT included here (most likely a later/hidden period). It is collector-level only.")


def main() -> None:
    parser = argparse.ArgumentParser(description="SampleSense read-only dataset inspection")
    parser.add_argument("--data-dir", default="dataset/raw", help="Folder containing the raw Kaggle CSVs")
    args = parser.parse_args()
    data_dir = Path(args.data_dir)

    frames = load(data_dir)
    required = [MAIN_FILE, THRESHOLD_FILE, COST_FILE, TRAIN_FILE, TEST_FILE]
    if any(name not in frames for name in required):
        raise SystemExit("Required files are missing - stopping.")

    h, th, costs = frames[MAIN_FILE], frames[THRESHOLD_FILE], frames[COST_FILE]
    check_reference_tables(h, th, costs)
    check_value_domains(h)
    check_missing(h)
    check_duplicates_and_keys(h)
    m = check_derived_flag(h, th, costs)
    check_collector_target(m, frames[TRAIN_FILE], frames[TEST_FILE], frames.get(SAMPLE_FILE))


if __name__ == "__main__":
    main()
