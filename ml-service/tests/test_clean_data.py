import pandas as pd
import pytest

from preprocessing.clean_data import (
    build_patients,
    build_specimens,
    parse_age,
    remove_exact_duplicates,
    resolve_duplicate_orders,
)


def order_row(order_id, specimen="S1", collector="C1", unit="U1", hi=10.0, site=None, time="08:00:00",
              orderable="LD", patient="P1", sex="Female", age="44"):
    return {
        "ORDER_ID": order_id, "ORDERABLE": orderable, "PATIENT_ID": patient, "PATIENT_AGE": age,
        "PATIENT_SEX": sex, "NURSING_UNIT": unit, "ENCOUNTER_TYPE": "Inpatient", "MEDICAL_SERVICE": "Medical",
        "SPECIMEN_ID": specimen, "SPECIMEN_TYPE": "Blood", "COLLECTOR_ID": collector, "DRAW_SITE": site,
        "COLLECTION_DAY": 6, "COLLECTION_TIME": time, "HEMOLYSIS_INDEX": hi,
    }


@pytest.mark.parametrize("raw, expected", [
    ("44", (44, "Exact")),
    ("<18", (None, "Under18")),
    (">89", (None, "Over89")),
    (None, (None, "Unknown")),
    ("abc", (None, "Unknown")),
])
def test_parse_age_never_invents_numbers(raw, expected):
    assert parse_age(raw) == expected


def test_exact_duplicates_are_removed():
    df = pd.DataFrame([order_row("O1"), order_row("O1"), order_row("O2")])
    cleaned, removed = remove_exact_duplicates(df)
    assert removed == 1
    assert len(cleaned) == 2


def test_duplicate_order_keeps_copy_with_collector_and_is_not_a_conflict():
    df = pd.DataFrame([order_row("O1", collector=None), order_row("O1", collector="C9")])
    orders, removed, conflicts = resolve_duplicate_orders(df)
    assert removed == 1
    assert conflicts == 0
    assert orders.loc[0, "COLLECTOR_ID"] == "C9"
    assert not orders.loc[0, "ORDER_HAS_SOURCE_CONFLICT"]


def test_duplicate_order_with_disagreeing_unit_is_flagged():
    df = pd.DataFrame([order_row("O1", unit="U1"), order_row("O1", unit="U2")])
    orders, _, conflicts = resolve_duplicate_orders(df)
    assert conflicts == 1
    assert len(orders) == 1
    assert orders.loc[0, "ORDER_HAS_SOURCE_CONFLICT"]


def test_specimen_uses_most_frequent_value_and_flags_disagreement():
    df = pd.DataFrame([
        order_row("O1", time="08:00:00"),
        order_row("O2", time="08:00:00"),
        order_row("O3", time="08:05:00"),
    ])
    df["ORDER_HAS_SOURCE_CONFLICT"] = False
    specimens = build_specimens(df)
    row = specimens.iloc[0]
    assert row["COLLECTION_TIME"] == "08:00:00"
    assert row["HAS_SOURCE_CONFLICT"]
    assert "COLLECTION_TIME" in row["CONFLICT_FIELDS"]


def test_missing_collector_on_one_order_is_filled_without_conflict():
    df = pd.DataFrame([order_row("O1", collector=None), order_row("O2", collector="C7")])
    df["ORDER_HAS_SOURCE_CONFLICT"] = False
    row = build_specimens(df).iloc[0]
    assert row["COLLECTOR_ID"] == "C7"
    assert not row["HAS_SOURCE_CONFLICT"]


def test_censored_age_is_kept_as_category():
    df = pd.DataFrame([order_row("O1", age=">89")])
    df["ORDER_HAS_SOURCE_CONFLICT"] = False
    row = build_specimens(df).iloc[0]
    assert row["PATIENT_AGE_CATEGORY"] == "Over89"
    assert pd.isna(row["PATIENT_AGE_YEARS"])


def test_patient_with_two_sexes_is_rejected():
    df = pd.DataFrame([order_row("O1", sex="Male"), order_row("O2", sex="Female")])
    with pytest.raises(ValueError):
        build_patients(df)
