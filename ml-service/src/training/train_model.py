"""
SampleSense - train, compare, calibrate and evaluate the collection-time hemolysis risk model.

Protocol (no leakage):
    - Time-based split on COLLECTION_DAY: train days 1-21, validation 22-26, test 27-31.
    - Collector history features use only EARLIER days.
    - Model SELECTION and CALIBRATION use validation only. The test split is evaluated ONCE at the end.
    - Secondary check: patient-grouped 5-fold cross-validation (no patient in both train and validation folds).
    - Everything is compared with (a) the no-skill rate and (b) a threshold-only baseline.

Outputs (ml-service/models/): model.joblib, metadata.json, evaluation_report.json

Usage (from the project root):
    .venv\\Scripts\\python.exe ml-service\\src\\training\\train_model.py
"""

from __future__ import annotations

import argparse
import hashlib
import json
import sys
from datetime import datetime, timezone
from pathlib import Path

import joblib
import numpy as np
from sklearn.calibration import CalibratedClassifierCV
from sklearn.frozen import FrozenEstimator
from sklearn.inspection import permutation_importance
from sklearn.metrics import average_precision_score, roc_auc_score
from sklearn.model_selection import GroupKFold

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))  # make ml-service/src importable

from evaluation.evaluate_model import best_f1_threshold, evaluate, risk_level_table  # noqa: E402
from feature_engineering.build_features import (FEATURE_SET_VERSION, TARGET_DEFINITION, FeatureContext,  # noqa: E402
                                                collector_history_by_day, collector_stats_all, features_frame,
                                                load_training_data, thresholds_from)
from training.compare_models import RANDOM_STATE, candidates  # noqa: E402

TRAIN_DAYS, VALIDATION_DAYS, TEST_DAYS = (1, 21), (22, 26), (27, 31)
CONTRACT_VERSION = "v1"
HIGH_RISK_MULTIPLIER = 3.0
MIN_REDRAW_PRECISION = 0.20
MIN_REDRAW_RECALL = 0.20


def main() -> None:
    parser = argparse.ArgumentParser(description="Train the SampleSense hemolysis risk model")
    parser.add_argument("--processed-dir", default="dataset/processed")
    parser.add_argument("--model-dir", default="ml-service/models")
    args = parser.parse_args()
    processed_dir, model_dir = Path(args.processed_dir), Path(args.model_dir)

    # ------------------------------------------------------------------ data and features
    records, y, days, frame = load_training_data(processed_dir)
    in_range = lambda r: (days >= r[0]) & (days <= r[1])  # noqa: E731
    train, val, test = in_range(TRAIN_DAYS), in_range(VALIDATION_DAYS), in_range(TEST_DAYS)
    train_prevalence = float(y[train].mean())

    context = FeatureContext(thresholds=thresholds_from(processed_dir), global_rate=train_prevalence)
    X = features_frame(records, context, collector_history_by_day(records, y, days))
    print(f"Specimens: {len(y)} (train {train.sum()}, validation {val.sum()}, test {test.sum()}); "
          f"positives {y.sum()} ({y.mean():.2%})")

    # ------------------------------------------------------------------ compare candidates on VALIDATION
    comparison, fitted = {}, {}
    for name, model in candidates().items():
        model.fit(X[train], y[train])
        p_val = model.predict_proba(X[val])[:, 1]
        comparison[name] = {"validationPrAuc": float(average_precision_score(y[val], p_val)),
                            "validationRocAuc": float(roc_auc_score(y[val], p_val))}
        fitted[name] = model
        print(f"  {name:22s} validation PR-AUC {comparison[name]['validationPrAuc']:.4f}  ROC-AUC {comparison[name]['validationRocAuc']:.4f}")

    selectable = {k: v for k, v in comparison.items() if k != "ThresholdOnlyBaseline"}
    best_name = max(selectable, key=lambda k: selectable[k]["validationPrAuc"])
    print(f"Selected on validation: {best_name}")

    # ------------------------------------------------------------------ patient-grouped CV (secondary check)
    groups = frame["PATIENT_ID"].to_numpy()
    development = train | val
    for name in [best_name, "ThresholdOnlyBaseline"]:
        scores = []
        for fold_train, fold_val in GroupKFold(n_splits=5).split(X[development], y[development], groups[development]):
            model = candidates()[name]
            Xd, yd = X[development], y[development]
            model.fit(Xd.iloc[fold_train], yd[fold_train])
            scores.append(average_precision_score(yd[fold_val], model.predict_proba(Xd.iloc[fold_val])[:, 1]))
        comparison[name]["patientGroupedCvPrAuc"] = {"mean": float(np.mean(scores)), "std": float(np.std(scores))}
        print(f"  {name:22s} patient-grouped CV PR-AUC {np.mean(scores):.4f} ± {np.std(scores):.4f}")

    # ------------------------------------------------------------------ calibrate on VALIDATION
    def calibrate(model):
        return CalibratedClassifierCV(FrozenEstimator(model), method="sigmoid").fit(X[val], y[val])

    final = calibrate(fitted[best_name])
    baseline = calibrate(fitted["ThresholdOnlyBaseline"])
    p_val = final.predict_proba(X[val])[:, 1]
    decision_threshold = best_f1_threshold(y[val], p_val)
    cutoffs = {"medium": train_prevalence, "high": HIGH_RISK_MULTIPLIER * train_prevalence}

    # ------------------------------------------------------------------ evaluate ONCE on TEST
    p_test = final.predict_proba(X[test])[:, 1]
    test_metrics = evaluate(y[test], p_test, decision_threshold)
    test_metrics["riskLevels"] = risk_level_table(y[test], p_test, cutoffs)
    baseline_test = evaluate(y[test], baseline.predict_proba(X[test])[:, 1], with_ci=True)

    pr = test_metrics["prAuc"]
    beats_no_skill = pr["ci95"][0] > test_metrics["prevalence"]
    beats_baseline = pr["value"] > baseline_test["prAuc"]["value"]
    is_calibrated = test_metrics["ece"] <= 0.01 and test_metrics["brierSkillScore"] > 0
    # A yes/no redraw flag drives action, so it needs minimal clinical usefulness, not just "better than chance".
    # (Criterion tightened after the first run showed 10% precision / 14% recall - too many false alarms.)
    at_threshold = test_metrics["atDecisionThreshold"]
    redraw_supported = beats_no_skill and at_threshold["precision"] >= MIN_REDRAW_PRECISION \
        and at_threshold["recall"] >= MIN_REDRAW_RECALL

    # ------------------------------------------------------------------ interpretability (validation)
    importance = permutation_importance(fitted[best_name], X[val], y[val], scoring="average_precision",
                                        n_repeats=5, random_state=RANDOM_STATE, n_jobs=1)
    top_features = sorted(({"feature": c, "meanDecreaseInPrAuc": float(m)}
                           for c, m in zip(X.columns, importance.importances_mean)),
                          key=lambda d: -d["meanDecreaseInPrAuc"])

    # ------------------------------------------------------------------ deployment context and artifact
    # Collector stats for live use come from ALL labelled data (the most recent knowledge); the shrinkage target
    # stays the training prevalence the model was fitted with.
    deployed_context = FeatureContext(thresholds=context.thresholds, collector_stats=collector_stats_all(records, y),
                                      global_rate=train_prevalence, prior_strength=context.prior_strength)
    model_dir.mkdir(parents=True, exist_ok=True)
    artifact_path = model_dir / "model.joblib"
    joblib.dump({
        "model": final,
        "context": deployed_context,
        "riskCutoffs": cutoffs,
        "decisionThreshold": decision_threshold,
        "redrawSupported": redraw_supported,
        "isCalibrated": is_calibrated,
        "featureSetVersion": FEATURE_SET_VERSION,
        "contractVersion": CONTRACT_VERSION,
    }, artifact_path)
    sha = hashlib.sha256(artifact_path.read_bytes()).hexdigest()
    version = f"hemo-risk-v1-{sha[:8]}"

    notes = _notes(beats_no_skill, beats_baseline, is_calibrated, redraw_supported, test_metrics, baseline_test)
    metrics_summary = {
        "split": {"trainDays": TRAIN_DAYS, "validationDays": VALIDATION_DAYS, "testDays": TEST_DAYS},
        "test": {k: test_metrics[k] for k in ["n", "positives", "prevalence", "prAuc", "rocAuc", "brier", "brierSkillScore", "ece",
                                              "atDecisionThreshold", "riskLevels"]},
        "thresholdOnlyBaselineTestPrAuc": baseline_test["prAuc"],
        "validationComparison": comparison,
        "decisions": {"beatsNoSkill": beats_no_skill, "beatsThresholdOnlyBaseline": beats_baseline,
                      "isCalibrated": is_calibrated, "redrawFlagSupported": redraw_supported},
        "riskCutoffs": cutoffs,
    }
    metadata = {
        "modelVersion": version,
        "algorithm": f"{best_name} + sigmoid calibration",
        "targetDefinition": TARGET_DEFINITION,
        "featureSetVersion": FEATURE_SET_VERSION,
        "contractVersion": CONTRACT_VERSION,
        "isCalibrated": is_calibrated,
        "trainedAt": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "artifactSha256": sha,
        "metrics": metrics_summary,
        "notes": notes,
    }
    (model_dir / "metadata.json").write_text(json.dumps(metadata, indent=2), encoding="utf-8")
    (model_dir / "evaluation_report.json").write_text(json.dumps({
        **metadata, "testFull": test_metrics, "thresholdOnlyBaselineTestFull": baseline_test,
        "permutationImportanceValidation": top_features}, indent=2), encoding="utf-8")

    print(json.dumps({"modelVersion": version, "decisions": metrics_summary["decisions"],
                      "testPrAuc": pr, "baselinePrAuc": baseline_test["prAuc"], "prevalence": test_metrics["prevalence"],
                      "rocAuc": test_metrics["rocAuc"], "ece": test_metrics["ece"],
                      "atDecisionThreshold": test_metrics["atDecisionThreshold"], "riskLevels": test_metrics["riskLevels"],
                      "topFeatures": top_features[:8]}, indent=2))
    print("NOTES:", notes)


def _notes(beats_no_skill, beats_baseline, is_calibrated, redraw_supported, test, baseline) -> str:
    parts = [
        f"Test PR-AUC {test['prAuc']['value']:.3f} (95% CI {test['prAuc']['ci95'][0]:.3f}-{test['prAuc']['ci95'][1]:.3f}) "
        f"vs no-skill {test['prevalence']:.3f} and threshold-only baseline {baseline['prAuc']['value']:.3f}.",
        "Beats no-skill with 95% confidence." if beats_no_skill else "Does NOT reliably beat the no-skill rate.",
        "Better than the threshold-only baseline." if beats_baseline else "Not better than the threshold-only baseline.",
        "Probabilities calibrated on validation (ECE <= 0.01 on test)." if is_calibrated else "Probabilities not well calibrated: none shown.",
        "Redraw flag enabled." if redraw_supported else
        (f"Redraw yes/no flag disabled: at the best threshold precision {test['atDecisionThreshold']['precision']:.0%} and recall "
         f"{test['atDecisionThreshold']['recall']:.0%} (minimum {MIN_REDRAW_PRECISION:.0%}/{MIN_REDRAW_RECALL:.0%}); returned as Unknown. "
         "Use the risk level, whose observed rates are reported per level."),
        "Target is rule-derived (HI >= threshold), not verified rejection. Use as decision support only.",
    ]
    return " ".join(parts)


if __name__ == "__main__":
    main()
