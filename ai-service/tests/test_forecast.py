from datetime import date,timedelta
from app.main import Observation,RunRequest,run_forecast

def test_forecast_horizon_and_metrics():
    observations=[Observation(variant_id=1,date=date(2025,1,6)+timedelta(days=7*i),units=10+(i%4)) for i in range(24)]
    r=run_forecast(RunRequest(observations=observations,horizon_weeks=4))
    assert len(r['forecasts'][0]['points'])==4
    assert r['baseline_mae']>=0 and r['model_mae']>=0
    assert r['model_version']=='rf-or-ma4-weekly-v3-holdout'
    assert r['evaluation'][0]['test_points'] >= 3
    assert r['selected_mae'] >= 0


def test_gap_is_not_silent_zero():
    from fastapi import HTTPException
    import pytest
    obs = [Observation(variant_id=2, date=date(2025, 1, 6)+timedelta(weeks=i), units=6)
           for i in range(20) if i != 9]
    with pytest.raises(HTTPException) as error:
        run_forecast(RunRequest(observations=obs))
    assert error.value.status_code == 422
    assert 'gaps' in str(error.value.detail)


def test_recent_stockout_prevents_invalid_forecast():
    from fastapi import HTTPException
    import pytest
    obs = [Observation(variant_id=3, date=date(2025, 1, 6)+timedelta(weeks=i),
                       units=6, stockout=(i == 19)) for i in range(20)]
    with pytest.raises(HTTPException) as error:
        run_forecast(RunRequest(observations=obs))
    assert 'stockout' in str(error.value.detail)


def test_weak_ml_uses_baseline_fallback_when_appropriate():
    obs = [Observation(variant_id=4, date=date(2025, 1, 6)+timedelta(weeks=i),
                       units=10) for i in range(24)]
    result = run_forecast(RunRequest(observations=obs))
    assert result['forecasts'][0]['selected_method'] in ('moving_average_4', 'random_forest')
    assert result['forecasts'][0]['validation_points'] >= 3
    assert all(point['units'] >= 0 for point in result['forecasts'][0]['points'])
