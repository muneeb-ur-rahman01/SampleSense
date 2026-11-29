"""
SampleSense - candidate models and the shared preprocessing pipeline.

Candidates (per the project brief): Logistic Regression, Decision Tree, Random Forest, Gradient Boosting
(HistGradientBoosting, the scalable scikit-learn implementation), plus a deliberately simple baseline that uses
ONLY the published thresholds of the ordered tests. A complex model is only worth deploying if it beats that.
No class re-weighting: probabilities must stay interpretable; calibration is fitted separately.
"""

from __future__ import annotations

from sklearn.compose import ColumnTransformer
from sklearn.ensemble import HistGradientBoostingClassifier, RandomForestClassifier
from sklearn.impute import SimpleImputer
from sklearn.linear_model import LogisticRegression
from sklearn.pipeline import Pipeline
from sklearn.preprocessing import OneHotEncoder, StandardScaler
from sklearn.tree import DecisionTreeClassifier

from feature_engineering.build_features import CATEGORICAL, NUMERIC, ORDERABLES, OrderablesBinarizer

RANDOM_STATE = 42


def preprocessor() -> ColumnTransformer:
    return ColumnTransformer(
        [
            ("categorical", OneHotEncoder(handle_unknown="infrequent_if_exist", min_frequency=30, sparse_output=False), CATEGORICAL),
            ("orderables", OrderablesBinarizer(min_count=30), [ORDERABLES]),
            ("numeric", Pipeline([("impute", SimpleImputer(strategy="median", add_indicator=True)),
                                  ("scale", StandardScaler())]), NUMERIC),
        ],
        sparse_threshold=0.0,
    )


def threshold_only_baseline() -> Pipeline:
    """Uses only the ordered tests' published thresholds - the 'rule of thumb' a lab already knows."""
    return Pipeline([
        ("features", ColumnTransformer([
            ("numeric", Pipeline([("impute", SimpleImputer(strategy="median")), ("scale", StandardScaler())]),
             ["log_min_threshold", "n_low_threshold"]),
        ])),
        ("model", LogisticRegression(max_iter=2000)),
    ])


def candidates() -> dict[str, Pipeline]:
    return {
        "ThresholdOnlyBaseline": threshold_only_baseline(),
        "LogisticRegression": Pipeline([("features", preprocessor()),
                                        ("model", LogisticRegression(C=0.3, max_iter=3000))]),
        "DecisionTree": Pipeline([("features", preprocessor()),
                                  ("model", DecisionTreeClassifier(max_depth=6, min_samples_leaf=80, random_state=RANDOM_STATE))]),
        "RandomForest": Pipeline([("features", preprocessor()),
                                  ("model", RandomForestClassifier(n_estimators=400, min_samples_leaf=25, max_features="sqrt",
                                                                   n_jobs=-1, random_state=RANDOM_STATE))]),
        "GradientBoosting": Pipeline([("features", preprocessor()),
                                      ("model", HistGradientBoostingClassifier(learning_rate=0.04, max_iter=300, max_leaf_nodes=15,
                                                                               min_samples_leaf=60, l2_regularization=1.0,
                                                                               early_stopping=False, random_state=RANDOM_STATE))]),
    }
