"""Reorder decision preview built from *stored forecast points* and current stock.

This is deterministic, auditable decision support, not an independent ML model.
No stock/order mutations take place here.
"""
from math import ceil, floor, isfinite
from pydantic import BaseModel, Field, model_validator


class ReplenishmentRequest(BaseModel):
    variant_id: int = Field(gt=0)
    weekly_forecast: list[float] = Field(min_length=1, max_length=52)
    available: int = Field(ge=0)
    incoming_before_lead: int = Field(default=0, ge=0)
    lead_time_days: int = Field(ge=1, le=365)
    safety_days: int = Field(default=7, ge=0, le=90)
    pack_size: int = Field(default=1, ge=1, le=10000)
    min_order_qty: int = Field(default=0, ge=0)
    unit_cost: float = Field(ge=0)
    budget: float | None = Field(default=None, ge=0)

    @model_validator(mode="after")
    def check_forecast(self):
        if any(not isfinite(n) or n < 0 for n in self.weekly_forecast):
            raise ValueError("Forecast values must be finite and non-negative")
        if not isfinite(self.unit_cost) or (self.budget is not None and not isfinite(self.budget)):
            raise ValueError("Currency inputs must be finite")
        # Reject extrapolation beyond the model's available forecast horizon.
        if self.lead_time_days + self.safety_days > len(self.weekly_forecast) * 7:
            raise ValueError("Forecast horizon too short for lead time plus safety window")
        return self


def demand_for_days(points: list[float], days: int) -> float:
    """Prorate predicted weekly units uniformly *within* each week (an assumption)."""
    full_weeks, remainder = divmod(days, 7)
    return sum(points[:full_weeks]) + (points[full_weeks] * remainder / 7 if remainder else 0.0)


def preview(req: ReplenishmentRequest) -> dict:
    demand_during_lead = demand_for_days(req.weekly_forecast, req.lead_time_days)
    target_demand = demand_for_days(req.weekly_forecast, req.lead_time_days + req.safety_days)
    safety_units = max(0, ceil(target_demand - demand_during_lead))
    inventory_position = req.available + req.incoming_before_lead
    shortage = max(0, ceil(target_demand - inventory_position - 1e-9))
    needed = max(shortage, req.min_order_qty) if shortage else 0
    unconstrained = ceil(needed / req.pack_size) * req.pack_size
    affordable = None
    if req.budget is not None and req.unit_cost > 0:
        affordable = floor((req.budget + 1e-9) / (req.unit_cost * req.pack_size)) * req.pack_size
    recommended = unconstrained if affordable is None else min(unconstrained, affordable)
    budget_limited = recommended < unconstrained
    if budget_limited and (recommended < req.min_order_qty or (shortage > 0 and recommended == 0)):
        # No feasible MOQ/pack within this budget. Never claim an infeasible PO.
        recommended = 0
    return {
        "variant_id": req.variant_id,
        "forecast_horizon_weeks": len(req.weekly_forecast),
        "lead_time_days": req.lead_time_days,
        "safety_days": req.safety_days,
        "demand_during_lead": round(demand_during_lead, 3),
        "demand_through_safety": round(target_demand, 3),
        "safety_stock_units": safety_units,
        "inventory_position": inventory_position,
        "unconstrained_qty": unconstrained,
        "suggested_qty": recommended,
        "budget_limited": budget_limited,
        "unmet_target_units": max(0, shortage - recommended),
        "purchase_cost": round(recommended * req.unit_cost, 2),
        "approved": False,
        "assumptions": [
            "Weekly demand is spread uniformly across each week.",
            "Incoming quantity is assumed to arrive before lead-time expiry.",
            "Safety window uses additional forecast demand, not a calibrated service level.",
            "This is a read-only preview; an admin must separately approve procurement.",
        ],
    }
