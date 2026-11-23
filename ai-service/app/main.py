"""Weekly demand forecasting: chronological validation, explicit small-data fallback.
No generated forecast is presented as a trained ML result without evaluation.
"""
import os
from datetime import date, timedelta
from collections import defaultdict
from typing import List
import numpy as np
import pandas as pd
from fastapi import FastAPI, HTTPException, Header, Depends
from pydantic import BaseModel, Field
from sklearn.ensemble import RandomForestRegressor

app=FastAPI(title="SMART TECH AI – Demand Forecast",version="0.1.0")
class Observation(BaseModel):
    variant_id:int
    date:date
    units:int=Field(ge=0)
    stockout:bool=False
class RunRequest(BaseModel):
    observations:List[Observation]
    horizon_weeks:int=Field(default=4,ge=1,le=12)
def protect(x_internal_key:str=Header(default="")):
    configured=os.getenv("AI_INTERNAL_KEY","")
    if not configured or x_internal_key!=configured:
        raise HTTPException(401,"Invalid internal service key")
@app.get('/health')
def health():return {'status':'ok','service':'smart-tech-ai'}

def mae(a,b):return float(np.mean(np.abs(np.asarray(a)-np.asarray(b))))
def rmse(a,b):return float(np.sqrt(np.mean((np.asarray(a)-np.asarray(b))**2)))
def wape(a,b):
    denominator=float(np.sum(np.abs(a)))
    return float(np.sum(np.abs(np.asarray(a)-np.asarray(b)))/denominator*100) if denominator>0 else None

def make_features(values, i):
    # Forecasting origin i: only observations before i are used.
    past=values[:i]
    return [past[-1],float(np.mean(past[-2:])),float(np.mean(past[-4:])),float(np.std(past[-4:])),i%52]

def _features_at(values, index):
    """Predict one next week from earlier observations only."""
    return make_features(np.asarray(values, dtype=float), index)


def _fit_rf(values, blocked, cutoff):
    """Training rows have a known label before cutoff and four safe lags."""
    candidates = [i for i in range(4, cutoff)
                  if not blocked[i] and not blocked[i-4:i].any()]
    if len(candidates) < 5:
        return None
    model = RandomForestRegressor(n_estimators=70, max_depth=5,
                                  min_samples_leaf=2, random_state=42, n_jobs=1)
    model.fit(np.asarray([_features_at(values, i) for i in candidates]),
              np.asarray([values[i] for i in candidates]))
    return model


def _backtest(values, blocked, start, end):
    """Expanding-origin one-step predictions; returns comparable paired points."""
    actual, baseline, ml = [], [], []
    for t in range(start, end):
        if blocked[t] or blocked[t-4:t].any():
            continue
        model = _fit_rf(values, blocked, t)
        if model is None:
            continue
        actual.append(float(values[t]))
        baseline.append(max(0., float(np.mean(values[t-4:t]))))
        ml.append(max(0., float(model.predict([_features_at(values, t)])[0])))
    return actual, baseline, ml


def run_forecast(req):
    """Forecast with a chronological model-selection window and untouched test window.

    Last 4 eligible calendar weeks are reserved as *test*; the preceding 4 weeks
    are the model-selection window. Training at each origin uses only older labels.
    Validation chooses RF vs MA4; the held-out test is scored *after* selection.
    Incomplete or stockout-tainted test histories are rejected, never filled with 0.
    A 20-week minimum keeps both evaluation windows meaningful.
    """
    if not req.observations:
        raise HTTPException(422, "No historical sales observations")
    bysku = defaultdict(list)
    for observation in req.observations:
        bysku[observation.variant_id].append(observation)
    forecasts, notes, evaluated, details = [], [], [], []
    for sku, observations in sorted(bysku.items()):
        weekly = defaultdict(lambda: [0, False])
        for observation in observations:
            monday = observation.date - timedelta(days=observation.date.weekday())
            weekly[monday][0] += observation.units
            weekly[monday][1] |= observation.stockout
        weeks = sorted(weekly)
        if not weeks:
            continue
        expected = [weeks[0] + timedelta(weeks=i)
                    for i in range((weeks[-1] - weeks[0]).days // 7 + 1)]
        if weeks != expected:
            notes.append(f"SKU {sku}: gaps in weekly observations; skipped, zero demand cannot be assumed")
            continue
        values = np.asarray([weekly[week][0] for week in weeks], dtype=float)
        blocked = np.asarray([weekly[week][1] for week in weeks], dtype=bool)
        if len(values) < 20:
            notes.append(f"SKU {sku}: only {len(values)} observed weeks (<20 for separate validation and test)")
            continue
        if blocked[-4:].any():
            notes.append(f"SKU {sku}: recent stockout affects test or forecast lags; skipped")
            continue
        test_start = len(values) - 4
        validation_start = test_start - 4
        vy, vb, vm = _backtest(values, blocked, validation_start, test_start)
        if len(vy) < 3:
            notes.append(f"SKU {sku}: fewer than three eligible validation points")
            continue
        selected = 'random_forest' if mae(vy, vm) < mae(vy, vb) else 'moving_average_4'
        ty, tb, tm = _backtest(values, blocked, test_start, len(values))
        if len(ty) < 3:
            notes.append(f"SKU {sku}: fewer than three eligible untouched test points")
            continue
        selected_preds = tm if selected == 'random_forest' else tb
        evaluated.append((ty, tb, tm, selected_preds))
        details.append({
            'variant_id': sku, 'selected_method': selected,
            'validation_points': len(vy), 'test_points': len(ty),
            'validation_mae_baseline': round(mae(vy, vb), 3),
            'validation_mae_rf': round(mae(vy, vm), 3),
            'test_mae_baseline': round(mae(ty, tb), 3),
            'test_mae_rf': round(mae(ty, tm), 3),
            'test_mae_selected': round(mae(ty, selected_preds), 3),
            'test_rmse_selected': round(rmse(ty, selected_preds), 3),
            'test_wape_selected': None if wape(ty, selected_preds) is None
                                  else round(wape(ty, selected_preds), 3)
        })
        model = _fit_rf(values, blocked, len(values)) if selected == 'random_forest' else None
        if selected == 'random_forest' and model is None:
            notes.append(f"SKU {sku}: unable to train selected model")
            continue
        simulated, points = list(values), []
        for step in range(req.horizon_weeks):
            prediction = (max(0., float(model.predict([_features_at(simulated, len(simulated))])[0]))
                          if model is not None else max(0., float(np.mean(simulated[-4:]))))
            simulated.append(prediction)
            target = weeks[-1] + timedelta(weeks=step + 1)
            points.append({'week_start': target.isoformat(), 'units': round(prediction, 2)})
        forecasts.append({'variant_id': sku, 'selected_method': selected,
                          'validation_points': len(vy), 'test_points': len(ty),
                          'points': points})
    if not evaluated:
        raise HTTPException(422, "Not enough complete, non-stockout history. " + "; ".join(notes))
    ys = [v for a, _, _, _ in evaluated for v in a]
    bs = [v for _, a, _, _ in evaluated for v in a]
    ms = [v for _, _, a, _ in evaluated for v in a]
    ss = [v for _, _, _, a in evaluated for v in a]
    bw, mw, sw = wape(ys, bs), wape(ys, ms), wape(ys, ss)
    return {
        'model_version': 'rf-or-ma4-weekly-v3-holdout',
        'baseline_mae': round(mae(ys, bs), 3), 'model_mae': round(mae(ys, ms), 3),
        'baseline_rmse': round(rmse(ys, bs), 3), 'model_rmse': round(rmse(ys, ms), 3),
        'baseline_wape': round(bw, 3) if bw is not None else -1,
        'model_wape': round(mw, 3) if mw is not None else -1,
        'selected_mae': round(mae(ys, ss), 3),
        'selected_rmse': round(rmse(ys, ss), 3),
        'selected_wape': round(sw, 3) if sw is not None else -1,
        'evaluation': details,
        'evaluation_protocol': '4-week validation for selection; final 4-week untouched test; expanding-origin predictions. Model metrics reflect test, not training.',
        'notes': 'Strict weekly observations and stockout-aware lags. WAPE=-1 means undefined. ' + '; '.join(notes),
        'forecasts': forecasts
    }

@app.post('/internal/forecast/run',dependencies=[Depends(protect)])
def forecast(req:RunRequest):return run_forecast(req)

# Decision-support scenario: hypothetical simulation; does not mutate inventory.
from .simulator import Scenario, simulate

@app.post('/internal/simulation/run', dependencies=[Depends(protect)])
def run_simulation(req: Scenario):
    return simulate(req)

# Auditable, read-only replenishment preview from stored forecast values.
from .replenishment import ReplenishmentRequest, preview

@app.post('/internal/replenishment/preview', dependencies=[Depends(protect)])
def replenishment_preview(req: ReplenishmentRequest):
    return preview(req)

# Descriptive monitoring of realized forecast errors; internal service access only.
from .monitoring import MonitorRequest, monitor

@app.post('/internal/forecast/monitor', dependencies=[Depends(protect)])
def forecast_monitor(req: MonitorRequest):
    return monitor(req)
