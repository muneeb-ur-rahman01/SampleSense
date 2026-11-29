"""
SampleSense - evaluation metrics for a rare-event (~2%) binary classifier.

PR-AUC (average precision) is the primary metric: with ~2% positives, ROC-AUC alone looks optimistic.
Every metric is reported next to its no-skill baseline, and PR-AUC comes with a bootstrap 95% CI.
"""

from __future__ import annotations

import numpy as np
from sklearn.metrics import (average_precision_score, brier_score_loss, confusion_matrix, f1_score,
                             precision_score, recall_score, roc_auc_score)


def pr_auc_with_ci(y: np.ndarray, p: np.ndarray, n_boot: int = 1000, seed: int = 7) -> dict:
    """Average precision with a percentile bootstrap 95% confidence interval."""
    rng = np.random.default_rng(seed)
    point = float(average_precision_score(y, p))
    scores = []
    for _ in range(n_boot):
        idx = rng.integers(0, len(y), len(y))
        if y[idx].sum() == 0:
            continue
        scores.append(average_precision_score(y[idx], p[idx]))
    low, high = np.percentile(scores, [2.5, 97.5])
    return {"value": point, "ci95": [float(low), float(high)]}


def expected_calibration_error(y: np.ndarray, p: np.ndarray, bins: int = 10) -> tuple[float, list[dict]]:
    """ECE with equal-frequency bins (stable for skewed probabilities) and the reliability table."""
    order = np.argsort(p)
    table, ece = [], 0.0
    for chunk in np.array_split(order, bins):
        if len(chunk) == 0:
            continue
        predicted, observed = float(p[chunk].mean()), float(y[chunk].mean())
        ece += len(chunk) / len(y) * abs(predicted - observed)
        table.append({"n": int(len(chunk)), "meanPredicted": round(predicted, 5), "observedRate": round(observed, 5)})
    return float(ece), table


def best_f1_threshold(y: np.ndarray, p: np.ndarray) -> float:
    """Decision threshold maximising F1 (chosen on VALIDATION data only)."""
    candidates = np.unique(np.quantile(p, np.linspace(0.5, 0.999, 300)))
    scores = [f1_score(y, p >= t, zero_division=0) for t in candidates]
    return float(candidates[int(np.argmax(scores))])


def threshold_metrics(y: np.ndarray, p: np.ndarray, threshold: float) -> dict:
    predicted = (p >= threshold).astype(int)
    tn, fp, fn, tp = confusion_matrix(y, predicted, labels=[0, 1]).ravel()
    return {
        "threshold": round(float(threshold), 6),
        "precision": float(precision_score(y, predicted, zero_division=0)),
        "recall": float(recall_score(y, predicted, zero_division=0)),
        "f1": float(f1_score(y, predicted, zero_division=0)),
        "confusionMatrix": {"tn": int(tn), "fp": int(fp), "fn": int(fn), "tp": int(tp)},
        "flaggedShare": float(predicted.mean()),
    }


def risk_level_table(y: np.ndarray, p: np.ndarray, cutoffs: dict) -> list[dict]:
    """Observed exceedance rate per predicted risk level: the levels are only useful if these rates differ."""
    levels = np.where(p >= cutoffs["high"], "High", np.where(p >= cutoffs["medium"], "Medium", "Low"))
    table = []
    for level in ["Low", "Medium", "High"]:
        mask = levels == level
        table.append({"level": level, "n": int(mask.sum()), "share": float(mask.mean()),
                      "observedRate": float(y[mask].mean()) if mask.any() else None})
    return table


def evaluate(y: np.ndarray, p: np.ndarray, decision_threshold: float | None = None, with_ci: bool = True) -> dict:
    prevalence = float(y.mean())
    brier = float(brier_score_loss(y, p))
    baseline_brier = float(brier_score_loss(y, np.full_like(p, prevalence, dtype=float)))
    ece, reliability = expected_calibration_error(y, p)
    result = {
        "n": int(len(y)),
        "positives": int(y.sum()),
        "prevalence": prevalence,
        "prAuc": pr_auc_with_ci(y, p) if with_ci else {"value": float(average_precision_score(y, p))},
        "prAucNoSkillBaseline": prevalence,
        "rocAuc": float(roc_auc_score(y, p)),
        "brier": brier,
        "brierNoSkillBaseline": baseline_brier,
        "brierSkillScore": 1 - brier / baseline_brier,
        "ece": ece,
        "reliability": reliability,
    }
    if decision_threshold is not None:
        result["atDecisionThreshold"] = threshold_metrics(y, p, decision_threshold)
    return result
