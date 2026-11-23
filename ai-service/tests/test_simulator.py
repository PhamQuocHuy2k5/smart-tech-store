from fastapi.testclient import TestClient
from app.main import app
from app.simulator import Scenario, simulate

BASE = dict(starting_stock=0, incoming_stock=0, predicted_weekly_demand=5,
            horizon_weeks=4, weekly_demand_cv=0, lead_time_weeks=0,
            unit_cost=100, unit_price=200, holding_cost_per_unit_week=0,
            lost_sale_penalty_per_unit=200, budget=2000,
            order_quantities=[0, 10, 20], trials=100, seed=42)

def test_simulation_is_deterministic_and_favors_sufficient_stock():
    a = simulate(Scenario(**BASE))
    b = simulate(Scenario(**BASE))
    assert a == b
    assert a['recommended_order_quantity'] == 20
    assert a['options'][0]['mean_lost_units'] == 20
    assert a['options'][2]['stockout_probability'] == 0

def test_budget_excludes_unaffordable_orders():
    data={**BASE, 'budget':1000}
    res=simulate(Scenario(**data))
    assert res['options'][-1]['feasible'] is False
    assert res['recommended_order_quantity'] == 10

def test_no_orders_arrive_before_lead_time():
    data={**BASE, 'lead_time_weeks':10}
    res=simulate(Scenario(**data))
    assert res['options'][-1]['mean_units_sold'] == 0

def test_endpoint_requires_internal_key(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY','sample-test-key')
    client=TestClient(app)
    assert client.post('/internal/simulation/run',json=BASE).status_code == 401
    r=client.post('/internal/simulation/run',json=BASE,headers={'x-internal-key':'sample-test-key'})
    assert r.status_code == 200
    assert r.json()['is_hypothetical']

def test_invalid_negative_inventory_rejected():
    client=TestClient(app)
    assert client.post('/internal/simulation/run',json={**BASE,'starting_stock':-5}).status_code == 401
    from pydantic import ValidationError
    try:
        Scenario(**{**BASE,'starting_stock':-5})
        assert False
    except ValidationError:
        pass
