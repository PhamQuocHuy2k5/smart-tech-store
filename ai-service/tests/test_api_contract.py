"""HTTP contract regression checks; no database or external provider required."""
from datetime import date, timedelta
from fastapi.testclient import TestClient
from app.main import app

client = TestClient(app)


def test_health_is_public():
    response = client.get('/health')
    assert response.status_code == 200
    assert response.json()['status'] == 'ok'


def test_forecast_requires_internal_key(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY', 'local-test-secret')
    response = client.post('/internal/forecast/run', json={'observations': []})
    assert response.status_code == 401
    response = client.post('/internal/forecast/run', headers={'X-Internal-Key': 'wrong'}, json={'observations': []})
    assert response.status_code == 401


def test_forecast_error_visible_with_authorization(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY', 'local-test-secret')
    response = client.post('/internal/forecast/run', headers={'X-Internal-Key': 'local-test-secret'}, json={'observations': []})
    assert response.status_code == 422


def test_forecast_endpoint_returns_evaluated_series(monkeypatch):
    monkeypatch.setenv('AI_INTERNAL_KEY', 'local-test-secret')
    observations = [dict(variant_id=1, date=(date(2025, 1, 6) + timedelta(weeks=i)).isoformat(), units=10+i%3, stockout=False) for i in range(23)]
    response = client.post('/internal/forecast/run', headers={'X-Internal-Key': 'local-test-secret'}, json={'observations': observations, 'horizon_weeks': 2})
    assert response.status_code == 200, response.text
    body = response.json()
    assert len(body['forecasts'][0]['points']) == 2
    assert body['forecasts'][0]['selected_method'] in {'moving_average_4', 'random_forest'}
