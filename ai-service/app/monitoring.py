"""Out-of-sample forecast monitoring: paired observations, reproducible risk alerts.

Monitoring is descriptive: flags are heuristic review triggers, not proof of drift.
No baseline is manufactured and undefined WAPE remains null.
"""
from datetime import date
from typing import List, Optional
import math
from pydantic import BaseModel, Field, model_validator


class ForecastActual(BaseModel):
    variant_id: int = Field(gt=0)
    week_start: date
    predicted_units: float = Field(ge=0, allow_inf_nan=False)
    actual_units: float = Field(ge=0, allow_inf_nan=False)
    model_version: str = Field(min_length=1, max_length=100)
    # Optional true, out-of-sample baseline for a paired comparison.
    baseline_units: Optional[float] = Field(default=None, ge=0, allow_inf_nan=False)


class MonitorRequest(BaseModel):
    observations: List[ForecastActual] = Field(min_length=1, max_length=20000)
    minimum_observations: int = Field(default=4, ge=2, le=100)
    wape_alert_threshold: float = Field(default=35.0, gt=0, le=500)
    bias_alert_threshold: float = Field(default=25.0, gt=0, le=500)

    @model_validator(mode='after')
    def check_duplicates(self):
        seen = set()
        for row in self.observations:
            key = (row.model_version, row.variant_id, row.week_start)
            if key in seen:
                raise ValueError('Duplicate (model_version, variant_id, week_start) observation')
            seen.add(key)
        return self


def _metrics(rows):
    n = len(rows)
    errors = [r.predicted_units - r.actual_units for r in rows]
    total = sum(r.actual_units for r in rows)
    mae = sum(abs(x) for x in errors) / n
    rmse = math.sqrt(sum(x*x for x in errors) / n)
    wape = 100 * sum(abs(x) for x in errors) / total if total else None
    # Bias in units/week and scaled bias; signed positive => systematic overforecast.
    bias_units = sum(errors) / n
    bias_pct = 100 * sum(errors) / total if total else None
    return {'mae': round(mae, 4), 'rmse': round(rmse, 4),
            'wape': None if wape is None else round(wape, 4),
            'bias_units': round(bias_units, 4),
            'bias_percent': None if bias_pct is None else round(bias_pct, 4)}


def monitor(req: MonitorRequest):
    groups = {}
    for row in req.observations:
        groups.setdefault((row.model_version, row.variant_id), []).append(row)
    results = []
    for (version, variant_id), rows in sorted(groups.items()):
        rows.sort(key=lambda x: x.week_start)
        scores = _metrics(rows)
        alerts = []
        if len(rows) < req.minimum_observations:
            alerts.append('INSUFFICIENT_OBSERVATIONS')
        else:
            if scores['wape'] is not None and scores['wape'] > req.wape_alert_threshold:
                alerts.append('HIGH_WAPE')
            if scores['bias_percent'] is not None and abs(scores['bias_percent']) > req.bias_alert_threshold:
                alerts.append('HIGH_BIAS')
        if scores['wape'] is None:
            alerts.append('UNDEFINED_WAPE_ZERO_ACTUAL')
        # Baseline comparison requires every observation in that series to have a real baseline.
        baseline = None
        if all(r.baseline_units is not None for r in rows):
            baseline_rows = [r.model_copy(update={'predicted_units': r.baseline_units}) for r in rows]
            baseline = _metrics(baseline_rows)
        results.append({'variant_id': variant_id, 'model_version': version,
                        'first_week': rows[0].week_start.isoformat(),
                        'last_week': rows[-1].week_start.isoformat(),
                        'observations': len(rows), 'metrics': scores,
                        'baseline_metrics': baseline,
                        'alerts': alerts,
                        'review_required': bool(alerts)})
    return {'series': results, 'series_count': len(results),
            'methodology': 'Matched realized weeks only. WAPE is undefined when sum(actual)=0. '
                           'Alerts are configurable heuristic review thresholds, not a causal or statistical drift test. '
                           'Baseline is included only when supplied for every paired week.'}
