# SampleSense Dataset

## Layout

| Folder | Contents | Rules |
|---|---|---|
| `raw/` | Original Kaggle CSV files | Never edited, renamed or overwritten. |
| `processed/` | Outputs of the cleaning pipeline | Always regenerated from `raw/` by code. |

### Raw files

| File | Rows | Granularity | Notes |
|---|---|---|---|
| `hemolysis_index_results.csv` | 101,174 | One row per laboratory order | Main dataset |
| `redraw_thresholds.csv` | 172 | One row per ORDERABLE | HI redraw threshold per test |
| `redraw_costs.csv` | 4 | One row per ENCOUNTER_TYPE | Redraw cost; currency not stated |
| `train.csv` | 1,343 | One row per COLLECTOR_ID | `RELEVANCE` = collector-level score |
| `test.csv` | 895 | One row per COLLECTOR_ID | No target |
| `sample_solution.csv` | 895 | One row per COLLECTOR_ID | Byte-identical content to `test.csv`; contains no answers |

Inspection script: `ml-service/src/data/dataset_inspection.py` (read-only).

## Processed outputs (Step 5)

Generate them with `.venv\Scripts\python.exe ml-service\src\preprocessing\clean_data.py`. Do not edit them by hand: the database importer checks each file against the SHA-256 recorded in `cleaning_report.json`.

| File | Rows | Notes |
|---|---|---|
| `orders_clean.csv` | 94,011 | 397 exact duplicate rows and 6,766 duplicate order rows removed. 12 orders flagged as conflicts |
| `specimens_clean.csv` | 42,951 | 28 specimens flagged as conflicts (mostly collection time differing between orders). 1,620 have no collector |
| `patients_clean.csv` | 6,605 | Code and sex only. Race is excluded |
| `thresholds_clean.csv`, `redraw_costs_clean.csv` | 172, 4 | Baseline reference values |
| `cleaning_report.json` | - | Counts, the rules applied, and SHA-256 of the raw and processed files |

Rule-derived results after import (HI >= threshold), checked in Python and SQL Server:
- **Orders:** 1,003 ThresholdExceeded, 92,876 BelowThreshold, 132 Unknown.
- **Specimens:** 859 ThresholdExceeded, 42,015 BelowThreshold, 77 Unknown.

## Known data-quality issues

- **Duplicate orders:** 7,159 `ORDER_ID`s appear twice (14,322 rows).
  - In 6,753 of them, one copy has a `COLLECTOR_ID` and the other has it empty.
  - There are 397 exact duplicate rows.
  - Some duplicates disagree on `NURSING_UNIT` (12), `ENCOUNTER_TYPE` (4) or `MEDICAL_SERVICE` (4).
- **Missing values:** `COLLECTOR_ID` 19.4%, `DRAW_SITE` 96.7%, `PATIENT_RACE` 1.6%, `HEMOLYSIS_INDEX` 135 rows.
- **`PATIENT_AGE`** is text and includes `>89` (834 rows) and `<18` (123 rows).
- **`COLLECTION_DAY`** is the day of the month only (1-31). There is no month or year.
- **`HEMOLYSIS_INDEX` is reported per order.** 2,896 specimens have differing HI values across their orders.
- **Inconsistent category values:** race includes both `White` and `Caucasian`. `SPECIMEN_TYPE` includes `UR/BLD` (4 rows) and `FLUID` (539 rows).

## Agreed decisions (approved 2026-11-24)

1. **Threshold rule.** An order is `ThresholdExceeded` when `HEMOLYSIS_INDEX >= HI_REDRAW_THRESHOLD` for its ORDERABLE. A missing HI gives `Unknown`.
2. **Specimen-level rule-derived label.** A specimen is `ThresholdExceeded` if any of its orders is. This is **rule-derived** and must never be described as a laboratory rejection.
   - Order level: about 1.05% of orders are positive.
   - Specimen level: about 2.0% of specimens are positive (859 of 42,877).
3. **De-duplication.**
   - Drop exact duplicate rows.
   - For a duplicated `ORDER_ID`, keep the row that has a `COLLECTOR_ID`.
   - If copies disagree on unit, encounter or service, keep the order and flag it as a data conflict rather than silently merging it.
4. **Collection-time model.**
   - Features: only information known at collection time.
   - Excluded: `HEMOLYSIS_INDEX` (leakage), `DRAW_SITE` (mostly missing) and `PATIENT_RACE` (fairness and minimum-necessary data).
   - Collector history must be computed from earlier data only.
   - Validation: time-based split on `COLLECTION_DAY`, plus a patient-grouped check.
5. **Honest reporting.** The positive class is about 2%, so the PR-AUC baseline is about 0.02. If a model does not clearly beat the baseline, report that.
6. **`RELEVANCE`.** It is a collector-level, cost-scaled score (e.g. 0.35715 = 357.15/1000) that cannot be reproduced from the provided rows. Use it only for optional collector-level analytics, never as a per-specimen label.
7. **`ActualSampleStatus`.** There are no verified laboratory outcomes in this dataset, so imported records have no actual status.
