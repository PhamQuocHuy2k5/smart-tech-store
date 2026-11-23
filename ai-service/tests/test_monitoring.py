from datetime import date, timedelta
import pytest
from fastapi.testclient import TestClient
from pydantic import ValidationError
from app.main import app
from app.monitoring import ForecastActual, MonitorRequest, monitor


def entries(actual, predicted, baseline=None, sku=10):
    return [ForecastActual(variant_id=sku, week_start=date(2026,1,5)+timedelta(weeks=i),
                           predicted_units=p, actual_units=a, model_version='forecast-v1',
                           baseline_units=None if baseline is None else baseline[i])
            for i,(a,p) in enumerate(zip(actual,predicted))]


def test_metrics_no_alert_when_accurate():
    out=monitor(MonitorRequest(observations=entries([10,10,10,10],[10,10,10,10])))
    r=out['series'][0]
    assert r['metrics']['wape']==0
    assert r['metrics']['mae']==0
    assert r['alerts']==[]
    assert r['baseline_metrics'] is None


def test_high_error_and_overforecast_flagged():
    r=monitor(MonitorRequest(observations=entries([5]*4,[15]*4)))['series'][0]
    assert r['metrics']['wape']==200
    assert r['metrics']['bias_percent']==200
    assert set(r['alerts'])=={'HIGH_WAPE','HIGH_BIAS'}


def test_underforecast_has_negative_bias():
    r=monitor(MonitorRequest(observations=entries([20]*4,[5]*4)))['series'][0]
    assert r['metrics']['bias_percent']==-75
    assert 'HIGH_BIAS' in r['alerts']


def test_zero_actual_has_undefined_wape_not_fake_zero():
    r=monitor(MonitorRequest(observations=entries([0]*4,[2]*4)))['series'][0]
    assert r['metrics']['wape'] is None
    assert r['metrics']['bias_percent'] is None
    assert 'UNDEFINED_WAPE_ZERO_ACTUAL' in r['alerts']


def test_insufficient_observations_does_not_make_quality_claim():
    r=monitor(MonitorRequest(observations=entries([5,5],[500,500])))['series'][0]
    assert r['alerts']==['INSUFFICIENT_OBSERVATIONS']


def test_baseline_only_when_all_pairs_present():
    r=monitor(MonitorRequest(observations=entries([10]*4,[12]*4,[10]*4)))['series'][0]
    assert r['baseline_metrics']['mae']==0
    rows=entries([10]*4,[12]*4,[10]*4)
    rows[-1].baseline_units=None
    assert monitor(MonitorRequest(observations=rows))['series'][0]['baseline_metrics'] is None


def test_duplicate_week_rejected():
    rows=entries([1]*4,[1]*4)
    with pytest.raises(ValidationError):
        MonitorRequest(observations=rows+[rows[0]])


def test_nan_and_negative_rejected():
    with pytest.raises(ValidationError):
        ForecastActual(variant_id=1, week_start=date.today(), actual_units=1,
                       predicted_units=float('nan'), model_version='v1')
    with pytest.raises(ValidationError):
        ForecastActual(variant_id=1, week_start=date.today(), actual_units=-1,
                       predicted_units=2, model_version='v1')


def test_protected_endpoint(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY','test-secret')
    client=TestClient(app)
    payload={'observations':[r.model_dump(mode='json') for r in entries([4]*4,[4]*4)]}
    assert client.post('/internal/forecast/monitor',json=payload).status_code==401
    response=client.post('/internal/forecast/monitor',json=payload,headers={'X-Internal-Key':'test-secret'})
    assert response.status_code==200, response.text
    assert response.json()['series'][0]['metrics']['wape']==0


def test_different_sku_and_models_separated():
    rows=entries([3]*4,[4]*4,sku=1)+entries([5]*4,[5]*4,sku=2)
    assert monitor(MonitorRequest(observations=rows))['series_count']==2
