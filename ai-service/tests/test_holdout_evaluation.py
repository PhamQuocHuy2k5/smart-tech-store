"""Regression tests: the forecast service must not score training as untouched test."""
from datetime import date, timedelta
import math
import pytest
from fastapi import HTTPException
from app.main import Observation, RunRequest, run_forecast


def sales(count: int, sku: int = 1, stockout_at=None):
    return [Observation(variant_id=sku, date=date(2025, 1, 6) + timedelta(weeks=i),
                        units=8 + (i % 5), stockout=i == stockout_at) for i in range(count)]


def test_four_week_untouched_test_is_reported_separately():
    result = run_forecast(RunRequest(observations=sales(28), horizon_weeks=2))
    line = result['evaluation'][0]
    assert line['validation_points'] == 4
    assert line['test_points'] == 4
    assert result['model_version'].endswith('holdout')
    assert result['evaluation_protocol'].startswith('4-week validation')
    assert len(result['forecasts'][0]['points']) == 2
    assert line['selected_method'] in {'random_forest', 'moving_average_4'}
    assert line['test_mae_selected'] >= 0


def test_validation_choice_is_not_based_on_blind_test():
    a = sales(28)
    result_a = run_forecast(RunRequest(observations=a))
    b = sales(28)
    for i in range(24, 28):
        b[i] = b[i].model_copy(update={'units': 100 + i})
    result_b = run_forecast(RunRequest(observations=b))
    # Validation stops before index 24; test-label changes must not affect method selection.
    assert result_a['evaluation'][0]['selected_method'] == result_b['evaluation'][0]['selected_method']
    assert result_a['evaluation'][0]['validation_mae_rf'] == result_b['evaluation'][0]['validation_mae_rf']


def test_nineteen_weeks_is_not_misreported_as_valid_evaluation():
    with pytest.raises(HTTPException) as err:
        run_forecast(RunRequest(observations=sales(19)))
    assert err.value.status_code == 422
    assert '<20' in str(err.value.detail)


def test_zero_demand_wape_is_explicitly_undefined():
    observations = [x.model_copy(update={'units': 0}) for x in sales(26)]
    result = run_forecast(RunRequest(observations=observations))
    assert result['baseline_wape'] == -1
    assert result['model_wape'] == -1
    assert result['selected_wape'] == -1
    assert result['evaluation'][0]['test_wape_selected'] is None
    assert not math.isnan(result['selected_mae'])


def test_multi_sku_evaluation_is_traceable():
    observations = sales(25, sku=7) + sales(25, sku=8)
    result = run_forecast(RunRequest(observations=observations))
    assert {r['variant_id'] for r in result['evaluation']} == {7, 8}
    assert {r['variant_id'] for r in result['forecasts']} == {7, 8}
