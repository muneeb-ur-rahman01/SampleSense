import math

import numpy as np

from feature_engineering.build_features import (CATEGORICAL, NUMERIC, FeatureContext, OrderablesBinarizer,
                                                collector_history_by_day, features_frame)

CONTEXT = FeatureContext(thresholds={"LD": 100.0, "Basic Met Plas": 250.0}, collector_stats={"C1": (100, 10)}, global_rate=0.02)


def request(**overrides):
    base = {"specimenType": "Blood", "encounterType": "Inpatient", "nursingUnit": "UNIT_1", "medicalService": "Medical",
            "collectorCode": "C1", "orderables": ["LD", "Basic Met Plas"], "collectionDayOfMonth": 5,
            "collectionTime": "06:00", "patientAgeYears": 44, "patientAgeCategory": "Exact", "patientSex": "Female"}
    return {**base, **overrides}


def test_no_post_collection_or_identifying_features():
    columns = set(features_frame([request()], CONTEXT).columns)
    forbidden = {"hemolysis_index", "draw_site", "race", "patient_id", "specimen_id", "order_id", "collection_day"}
    assert not columns & forbidden
    assert set(CATEGORICAL + NUMERIC) <= columns


def test_threshold_and_time_features():
    row = features_frame([request()], CONTEXT).iloc[0]
    assert row["log_min_threshold"] == math.log(100.0)
    assert row["n_low_threshold"] == 1
    assert row["n_orders"] == 2
    assert math.isclose(row["hour_sin"], 1.0)  # 06:00 is a quarter of the day


def test_censored_age_is_not_turned_into_a_number():
    row = features_frame([request(patientAgeYears=None, patientAgeCategory="Over89")], CONTEXT).iloc[0]
    assert np.isnan(row["age_years"])
    assert row["age_category"] == "Over89"


def test_unknown_collector_falls_back_to_global_rate():
    row = features_frame([request(collectorCode="NEW")], CONTEXT).iloc[0]
    assert math.isclose(row["collector_prior_rate"], 0.02)
    assert row["collector_log_n"] == 0


def test_collector_history_uses_only_earlier_days():
    records = [request(collectorCode="C9")] * 4
    y = np.array([1, 0, 1, 1])
    days = np.array([1, 1, 2, 3])
    history = collector_history_by_day(records, y, days)
    assert history == [(0, 0), (0, 0), (2, 1), (3, 2)]  # same-day and future labels never included


def test_orderables_binarizer_pools_rare_tests():
    binarizer = OrderablesBinarizer(min_count=2).fit([["LD"], ["LD", "Rare"]])
    matrix = binarizer.transform([["LD", "Rare", "Unseen"]])
    assert list(binarizer.get_feature_names_out()) == ["ordered__LD", "ordered__other"]
    assert matrix.tolist() == [[1.0, 2.0]]
