"""Decision-engine tests with exact, independently checkable quantities."""
from fastapi.testclient import TestClient
import pytest
from pydantic import ValidationError
from app.main import app
from app.replenishment import ReplenishmentRequest, preview, demand_for_days


def payload(**kwargs):
    data = dict(variant_id=7, weekly_forecast=[14, 21, 28, 35], available=10,
                incoming_before_lead=0, lead_time_days=7, safety_days=7,
                pack_size=1, min_order_qty=0, unit_cost=100.0, budget=None)
    data.update(kwargs)
    return ReplenishmentRequest(**data)

def test_demand_prorated():
    assert demand_for_days([14, 21], 10) == 23

def test_reorder_math():
    result = preview(payload())
    assert result['demand_during_lead'] == 14
    assert result['demand_through_safety'] == 35
    assert result['safety_stock_units'] == 21
    assert result['inventory_position'] == 10
    assert result['suggested_qty'] == 25
    assert result['purchase_cost'] == 2500
    assert result['approved'] is False

def test_incoming_decreases_order():
    assert preview(payload(incoming_before_lead=12))['suggested_qty'] == 13

def test_no_replenishment_when_covered():
    assert preview(payload(available=100))['suggested_qty'] == 0

def test_pack_and_minimum():
    r = preview(payload(available=32, pack_size=6, min_order_qty=10))
    assert r['suggested_qty'] == 12

def test_budget_caps_order():
    r = preview(payload(budget=1700, pack_size=5))
    assert r['suggested_qty'] == 15
    assert r['budget_limited'] is True
    assert r['unmet_target_units'] == 10

def test_infeasible_minimum_is_not_proposed():
    r = preview(payload(min_order_qty=12, pack_size=6, budget=500, available=32))
    assert r['suggested_qty'] == 0
    assert r['budget_limited'] is True

def test_insufficient_forecast_rejected():
    with pytest.raises(ValidationError):
        payload(lead_time_days=29, safety_days=7)

def test_negative_forecast_rejected():
    with pytest.raises(ValidationError):
        payload(weekly_forecast=[10, -1, 12, 14])

def test_endpoint_requires_valid_key(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY', 'integration-test-key')
    client = TestClient(app)
    body=payload().model_dump()
    assert client.post('/internal/replenishment/preview',json=body).status_code == 401
    good=client.post('/internal/replenishment/preview',json=body,headers={'X-Internal-Key':'integration-test-key'})
    assert good.status_code == 200, good.text
    assert good.json()['suggested_qty'] == 25

def test_endpoint_rejects_short_horizon(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY', 'integration-test-key')
    client=TestClient(app)
    body=payload().model_dump()
    body['lead_time_days']=40
    assert client.post('/internal/replenishment/preview',json=body,headers={'X-Internal-Key':'integration-test-key'}).status_code==422
