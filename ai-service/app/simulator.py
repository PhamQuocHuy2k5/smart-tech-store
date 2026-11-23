"""Inventory decision sandbox (not a calibrated real-world digital twin).

Monte Carlo samples independent weekly demand with user-supplied dispersion.
It never edits a purchase order or production inventory. All monetary values VND.
"""
from typing import Literal
import numpy as np
from pydantic import BaseModel, Field, model_validator

class Scenario(BaseModel):
    starting_stock: int = Field(ge=0, le=100000)
    incoming_stock: int = Field(default=0, ge=0, le=100000)
    predicted_weekly_demand: float = Field(ge=0, le=100000)
    horizon_weeks: int = Field(default=4, ge=1, le=52)
    weekly_demand_cv: float = Field(default=0.25, ge=0, le=3)
    lead_time_weeks: int = Field(default=1, ge=0, le=52)
    unit_cost: float = Field(ge=0, le=1e12)
    unit_price: float = Field(ge=0, le=1e12)
    holding_cost_per_unit_week: float = Field(default=0, ge=0, le=1e9)
    lost_sale_penalty_per_unit: float = Field(default=0, ge=0, le=1e9)
    budget: float = Field(default=0, ge=0, le=1e15)
    order_quantities: list[int] = Field(default_factory=lambda: [0, 10, 20], min_length=1, max_length=12)
    trials: int = Field(default=500, ge=100, le=3000)
    seed: int = Field(default=42, ge=0, le=2147483647)

    @model_validator(mode='after')
    def validate_scenario(self):
        if len(set(self.order_quantities)) != len(self.order_quantities):
            raise ValueError('order_quantities must be distinct')
        if any(q < 0 or q > 100000 for q in self.order_quantities):
            raise ValueError('order_quantities outside permitted range')
        if self.unit_price < self.unit_cost:
            raise ValueError('unit_price must be >= unit_cost for this simplified gross-margin model')
        return self

def simulate(s: Scenario) -> dict:
    rng = np.random.default_rng(s.seed)
    mean = s.predicted_weekly_demand
    std = mean * s.weekly_demand_cv
    # Common random numbers across candidate orders ensure fair paired comparison.
    demand = np.maximum(0, np.rint(rng.normal(mean, std, (s.trials, s.horizon_weeks)))).astype(int)
    options = []
    for qty in sorted(s.order_quantities):
        purchase_cost = qty * s.unit_cost
        if purchase_cost > s.budget:
            options.append({'order_quantity':qty, 'feasible':False, 'reason':'Vượt ngân sách'})
            continue
        stock = np.full(s.trials, s.starting_stock, dtype=int)
        short = np.zeros(s.trials, dtype=int)
        sold = np.zeros(s.trials, dtype=int)
        holding = np.zeros(s.trials, dtype=float)
        stockout = np.zeros(s.trials, dtype=bool)
        for week in range(s.horizon_weeks):
            if week == s.lead_time_weeks:
                stock += qty + s.incoming_stock
            # Orders not delivered inside horizon remain unreceived.
            needed = demand[:, week]
            filled = np.minimum(stock, needed)
            missed = needed - filled
            stockout |= missed > 0
            short += missed
            sold += filled
            stock -= filled
            holding += stock * s.holding_cost_per_unit_week
        # Purchase cost is a cash commitment; gross margin only on products sold.
        gross_margin = sold * (s.unit_price - s.unit_cost)
        objective = gross_margin - holding - short * s.lost_sale_penalty_per_unit
        options.append({
            'order_quantity':qty,'feasible':True,
            'stockout_probability':round(float(np.mean(stockout)),4),
            'mean_lost_units':round(float(np.mean(short)),2),
            'mean_units_sold':round(float(np.mean(sold)),2),
            'mean_ending_stock':round(float(np.mean(stock)),2),
            'mean_gross_margin':round(float(np.mean(gross_margin)),2),
            'mean_holding_cost':round(float(np.mean(holding)),2),
            'mean_objective':round(float(np.mean(objective)),2),
            'purchase_cost':round(purchase_cost,2),
        })
    feasible = [x for x in options if x['feasible']]
    selected = max(feasible, key=lambda x:(x['mean_objective'],-x['order_quantity'])) if feasible else None
    return {
        'simulation_version':'inventory-monte-carlo-v1',
        'is_hypothetical':True,
        'assumptions':'Independent normally-distributed weekly demand rounded to nonnegative units; same simulated demand across options; purchases arrive after lead time; incoming stock arrives with purchase; excludes taxes, returns, fixed shipping, lost-sale carryover and real supplier constraints.',
        'seed':s.seed,'trials':s.trials,'horizon_weeks':s.horizon_weeks,
        'options':options,'recommended_order_quantity':selected['order_quantity'] if selected else None,
        'selection_rule':'Maximum simulated mean gross margin less holding cost and lost-sale penalty under specified budget, with smallest order quantity on ties. Admin approval required.'
    }
