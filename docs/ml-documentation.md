# SampleSense: ML Model Documentation

Model version: **`hemo-risk-v1-8d7e2152`** (RandomForest + sigmoid calibration, feature set `fs-v1`, contract `v1`)
Full numbers: `ml-service/models/evaluation_report.json`

## 1. What the model predicts, and what it does not

| | |
|---|---|
| **Question** | At collection time, before any measurement, how likely is this specimen to have at least one order whose hemolysis index (HI) is at or above that test's redraw threshold? |
| **Label** | Rule-derived: `ThresholdExceeded` if any order has HI ≥ its orderable threshold. |
| **Not predicted** | Verified laboratory rejection. The dataset contains no verified outcomes. |
| **Use** | Decision support only, such as extra care at collection. It never changes results or verified outcomes. |

## 2. Data and validation design

- **Source:** `dataset/processed/` (output of `clean_data.py`): 42,874 specimens with a known label. The 77 specimens whose status is Unknown are excluded. 2.00% are positive.
- **Time-based split** by `COLLECTION_DAY`:

| Split | Days | Specimens | Positives | Used for |
|---|---|---|---|---|
| Train | 1–21 | 29,468 | 582 | Fitting |
| Validation | 22–26 | 6,534 | 120 | Model selection, calibration, decision threshold |
| Test | 27–31 | 6,872 | 157 | **One** final evaluation |

- **Secondary check:** patient-grouped 5-fold cross-validation, so no patient appears in both the training and validation folds.
- **Leakage controls:**
  - The HI is never a feature.
  - Collector history uses **earlier days only**.
  - Training and serving build features with the same function.
  - The API rejects unknown fields, so a request containing `hemolysisIndex` returns 422.

## 3. Features (collection-time only)

- **Encoded categories:** specimen type, encounter type, nursing unit, medical service, age category and sex.
- **Ordered tests:** encoded one column per test.
- **Number of orders.**
- **Threshold features:** the lowest published threshold among the ordered tests (log), and how many ordered tests have a threshold ≤ 100.
- **Time of day:** cyclical sine/cosine.
- **Age in years:** only when the exact age is known; `<18` and `>89` stay as categories.
- **Collector's past exceedance rate:** shrunk toward the overall rate, plus the collector's volume.

**Excluded:** HI (that's the outcome), draw site (97% missing), race (excluded by agreement), all identifiers, and day of month.

## 4. Model comparison (validation, days 22–26)

| Model | PR-AUC | ROC-AUC |
|---|---|---|
| No skill (prevalence) | 0.018 | 0.500 |
| Threshold-only baseline (published thresholds of the ordered tests) | 0.036 | 0.665 |
| Logistic Regression | 0.058 | 0.727 |
| Decision Tree | 0.050 | 0.705 |
| **Random Forest (selected)** | **0.061** | **0.730** |
| Gradient Boosting (HistGradientBoosting) | 0.053 | 0.692 |

**Patient-grouped CV PR-AUC:** Random Forest 0.070 ± 0.008; threshold-only baseline 0.042 ± 0.002.

## 5. Final test results (days 27–31, evaluated once)

| Metric | Model | Reference |
|---|---|---|
| PR-AUC | **0.070** (95% CI 0.054–0.099) | No skill 0.023 · threshold-only 0.047 |
| ROC-AUC | 0.735 | 0.5 |
| Brier score | 0.0220 | No skill 0.0223 (skill score +0.016) |
| Expected calibration error | 0.007 | — |

**Risk levels:**
- **Cut-offs:** Low < 1.98%; Medium 1.98–5.93%; High ≥ 5.93%. That is 1× and 3× the training prevalence.

| Level | Share of test specimens | Observed exceedance rate |
|---|---|---|
| Low | 80.6% | 1.3% |
| Medium | 16.3% | 5.4% |
| High | 3.1% | **11.6%** |

**Yes/no redraw flag:**
- **Best threshold on validation:** precision 10%, recall 14% on test.
- **Below the minimum:** the required minimum is 20%/20% (criterion tightened after the first run).
- **Result:** the service returns `predictedRedrawRisk = "Unknown"`.

**Most influential features** (permutation importance, validation): lowest threshold of the ordered tests, count of low-threshold tests, nursing unit, the ordered tests themselves, medical service, collector volume, and number of orders.

## 6. Honest interpretation

- **There is a real but modest signal.** The model is about **3× better than chance** and **~1.5× better than the threshold-only rule** on PR-AUC, and the confidence interval excludes chance.
- **Risk levels are meaningful in aggregate.** "High" specimens exceeded about 9× more often than "Low" ones, but nearly 9 in 10 "High" specimens were still fine.
- **Probabilities are calibrated overall (ECE 0.007) but compressed.** Most predictions lie between 1% and 6%. The second-highest decile under-predicts (2.2% predicted vs 4.5% observed).
- **Not suitable for automatic decisions.** The yes/no redraw flag is therefore disabled.
- **Limitations:**
  - The label is rule-derived, not a verified rejection.
  - The data covers a single month with day-of-month only.
  - Collector statistics are frozen at training time.
  - Only one dataset, with no external validation.

## 7. Governance in the application

1. **Registration and activation.** The model is registered from the service (`POST /api/ml-models/sync`) as **inactive**. An admin reviews these metrics and activates it.
2. **Only the active version is accepted.** A prediction from any other version is stored as `Failed`.
3. **Every request is stored** with its input features, model version and timestamps. That includes unavailable and failed requests, and nothing is fabricated.
4. **Probabilities** are stored and shown only when the version is calibrated.
5. **Integrity.** The model file's SHA-256 is checked before loading; a mismatch leaves the service in a degraded state that answers 503.

## 8. Reproduce

```
.venv\Scripts\python.exe ml-service\src\preprocessing\clean_data.py
.venv\Scripts\python.exe ml-service\src\training\train_model.py
cd ml-service && ..\.venv\Scripts\python.exe -m pytest
```

The model is deterministic (fixed random seed). A retrained artifact gets a new version label (derived from its hash), and an admin must register and activate it before use.
