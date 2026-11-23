using Microsoft.EntityFrameworkCore;

namespace SmartTech.Api;

/// <summary>
/// Auditable SQL-backed decision support. These are descriptive/rule-based insights,
/// NOT trained churn/fraud models and NOT a generative language model.
/// No writes and no arbitrary SQL generated from user input.
/// </summary>
public static class DecisionSupport
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/admin/risk/overview", async (StoreDb db, CancellationToken ct) =>
        {
            var now = DateTime.UtcNow;
            var start = now.AddDays(-90);
            var orders = await db.Orders.AsNoTracking()
                .Where(o => o.CreatedAt >= start)
                .Select(o => new { o.Id, o.UserId, o.Number, o.Status, o.Total, o.CreatedAt })
                .ToListAsync(ct);
            var orderIds = orders.Select(o => o.Id).ToList();
            var items = await db.OrderItems.AsNoTracking()
                .Where(i => orderIds.Contains(i.OrderId))
                .Select(i => new { i.OrderId, i.Quantity }).ToListAsync(ct);
            var quantityByOrder = items.GroupBy(i => i.OrderId)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.Quantity));
            var cancelled = orders.Count(o => o.Status == "Cancelled");
            var flags = new List<object>();
            foreach (var o in orders.OrderByDescending(o => o.CreatedAt))
            {
                // These are operational review triggers, never proof of wrongdoing.
                if (quantityByOrder.GetValueOrDefault(o.Id) >= 20)
                    flags.Add(new { o.Number, rule = "LARGE_ORDER", detail = "Tổng số lượng trong đơn từ 20 trở lên", o.CreatedAt });
            }
            foreach (var customer in orders.GroupBy(o => o.UserId))
            {
                var chronological = customer.OrderBy(o => o.CreatedAt).ToArray();
                for (var index = 1; index < chronological.Length; index++)
                    if ((chronological[index].CreatedAt - chronological[index - 1].CreatedAt).TotalMinutes <= 5)
                        flags.Add(new { chronological[index].Number, rule = "RAPID_REPEAT", detail = "Hai đơn của cùng khách trong vòng 5 phút", chronological[index].CreatedAt });
            }
            var warranties = await db.Warranties.AsNoTracking()
                .CountAsync(w => w.StartsAt >= start, ct);
            var stock = await db.Inventory.AsNoTracking()
                .Select(i => new { i.OnHand, i.Reserved }).ToListAsync(ct);
            return Results.Ok(new {
                periodDays = 90, orderCount = orders.Count, cancelledOrders = cancelled,
                cancellationRatePercent = orders.Count == 0 ? (double?)null : Math.Round(100.0 * cancelled / orders.Count, 2),
                warrantiesStarted = warranties,
                lowAvailableStockSkus = stock.Count(i => i.OnHand - i.Reserved <= 5),
                flags = flags.Take(100).ToArray(),
                methodology = "Descriptive rule-based monitoring of actual SQL records. LARGE_ORDER: >=20 units; RAPID_REPEAT: same customer orders <=5 minutes. Flags are not fraud, churn, return-risk or ML predictions."
            });
        }).RequireAuthorization("AdminOnly");

        app.MapPost("/api/admin/copilot/ask", async (CopilotQuestion question, StoreDb db, CancellationToken ct) =>
        {
            var q = (question.Question ?? "").Trim();
            if (q.Length < 3 || q.Length > 300)
                return Results.BadRequest(new { error = "Câu hỏi phải dài 3–300 ký tự." });
            // Fixed, auditable intent routing. Unknown questions are declined;
            // there is no LLM and no free-form database execution.
            var lower = q.ToLowerInvariant();
            string intent;
            if (lower.Contains("lợi nhuận") || lower.Contains("profit")) intent = "profit";
            else if (lower.Contains("doanh thu") || lower.Contains("revenue")) intent = "revenue";
            else if (lower.Contains("tồn kho") || lower.Contains("hết hàng") || lower.Contains("stock")) intent = "inventory";
            else if (lower.Contains("đơn hàng") || lower.Contains("orders")) intent = "orders";
            else return Results.Ok(new { mode = "rule-based-sql", supported = false,
                answer = "Mình chỉ hỗ trợ hỏi về doanh thu, lợi nhuận, đơn hàng và tồn kho từ SQL Server. Hãy chọn một câu hỏi gợi ý.",
                intent = "unsupported", periodDays = 30 });

            var since = DateTime.UtcNow.AddDays(-30);
            string answer;
            object facts;
            switch (intent)
            {
                case "revenue":
                case "profit":
                {
                    var completed = await db.Orders.AsNoTracking().Where(o => o.Status == "Completed" && o.CreatedAt >= since)
                        .Select(o => new { o.Total, Items = o.Items.Select(i => new { i.UnitCost, i.Quantity }).ToList() }).ToListAsync(ct);
                    var revenue = completed.Sum(o => o.Total);
                    var cost = completed.SelectMany(o => o.Items).Sum(i => i.UnitCost * i.Quantity);
                    var amount = intent == "profit" ? revenue - cost : revenue;
                    answer = intent == "profit"
                        ? $"Lợi nhuận gộp của {completed.Count} đơn hoàn tất tạo trong 30 ngày gần đây: {amount:N0} VND (doanh thu {revenue:N0} trừ giá vốn {cost:N0})."
                        : $"Doanh thu của {completed.Count} đơn hoàn tất tạo trong 30 ngày gần đây: {amount:N0} VND. Không tính đơn hủy/chưa hoàn tất.";
                    facts = new { revenue, cost, grossProfit = revenue - cost, completedOrders = completed.Count };
                    break;
                }
                case "inventory":
                {
                    var balances = await db.Inventory.AsNoTracking().Select(i => new { i.OnHand, i.Reserved }).ToListAsync(ct);
                    var low = balances.Count(i => i.OnHand - i.Reserved <= 5);
                    var unavailable = balances.Count(i => i.OnHand - i.Reserved <= 0);
                    answer = $"Kho hiện có {balances.Count} SKU được ghi nhận, trong đó {low} SKU khả dụng không quá 5 và {unavailable} SKU hết khả dụng. Các ngưỡng là quy tắc vận hành, không phải dự báo AI.";
                    facts = new { totalSku = balances.Count, lowStockSku = low, unavailableSku = unavailable };
                    break;
                }
                default:
                {
                    var grouped = await db.Orders.AsNoTracking().Where(o => o.CreatedAt >= since)
                        .GroupBy(o => o.Status).Select(g => new { status = g.Key, count = g.Count() }).ToListAsync(ct);
                    var total = grouped.Sum(g => g.count);
                    answer = $"Trong 30 ngày gần đây có {total} đơn hàng trong SQL Server. Phân loại: " +
                        (grouped.Count == 0 ? "chưa có dữ liệu." : string.Join(", ", grouped.Select(g => $"{g.status}: {g.count}")) + ".");
                    facts = grouped;
                    break;
                }
            }
            return Results.Ok(new { mode = "rule-based-sql", supported = true, intent, periodDays = 30, answer, facts });
        }).RequireAuthorization("AdminOnly");
    }
}

public sealed record CopilotQuestion(string? Question);
