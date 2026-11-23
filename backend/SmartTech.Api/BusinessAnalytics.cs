using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace SmartTech.Api;

// Reporting-only queries; never mutate orders or inventory.
public static class BusinessAnalytics
{
    public static void Map(WebApplication app)
    {
        app.MapGet("/api/admin/analytics", async (DateTime? from, DateTime? to, string? group, StoreDb db) =>
        {
            var range = Validate(from, to, group);
            if (range.Error is not null) return Results.BadRequest(new { error = range.Error });
            return Results.Ok(await Build(db, range.Start, range.End, range.Group));
        }).RequireAuthorization("AdminOnly");

        app.MapGet("/api/admin/analytics.xlsx", async (DateTime? from, DateTime? to, string? group, StoreDb db) =>
        {
            var range = Validate(from, to, group);
            if (range.Error is not null) return Results.BadRequest(new { error = range.Error });
            var result = await Build(db, range.Start, range.End, range.Group);
            using var wb = new XLWorkbook();
            var summary = wb.AddWorksheet("Tong quan");
            AddHeader(summary, "SMART TECH STORE | BUSINESS ANALYTICS");
            summary.Cell(3, 1).Value = "Từ (UTC)"; summary.Cell(3, 2).Value = result.From;
            summary.Cell(4, 1).Value = "Đến (UTC, không gồm)"; summary.Cell(4, 2).Value = result.ToExclusive;
            summary.Cell(5, 1).Value = "Chu kỳ"; summary.Cell(5, 2).Value = result.Group;
            summary.Cell(7, 1).Value = "Doanh thu đã hoàn tất"; summary.Cell(7, 2).Value = result.Revenue;
            summary.Cell(8, 1).Value = "Giá vốn"; summary.Cell(8, 2).Value = result.Cost;
            summary.Cell(9, 1).Value = "Lợi nhuận gộp"; summary.Cell(9, 2).FormulaA1 = "=B7-B8";
            summary.Cell(10, 1).Value = "Doanh thu kỳ trước"; summary.Cell(10, 2).Value = result.PreviousRevenue;
            summary.Cell(11, 1).Value = "Thay đổi doanh thu %";
            summary.Cell(11, 2).FormulaA1 = "=IF(B10=0,\"\",(B7-B10)/B10)";
            summary.Cell(11, 2).Style.NumberFormat.Format = "0.00%";
            summary.Cell(13, 1).Value = "Quy ước";
            summary.Cell(13, 2).Value = "Chỉ tính đơn Completed; dùng giá và giá vốn lưu tại thời điểm đặt hàng.";
            summary.Cell(14, 2).Value = "Kỳ trước có độ dài bằng kỳ được lọc, ngay trước ngày bắt đầu.";
            summary.Cell(15, 2).Value = "AI approval không chứng minh tăng lợi nhuận thực tế.";

            WriteTable(wb, "Doanh thu theo ky", new[] { "Kỳ", "Doanh thu", "Giá vốn", "Lợi nhuận", "Số đơn" },
                result.Trend.Select(x => new object?[] { x.Period, x.Revenue, x.Cost, x.Profit, x.Orders }));
            WriteTable(wb, "Top doanh thu", new[] { "SKU", "Sản phẩm", "Số lượng bán", "Doanh thu", "Giá vốn", "Lợi nhuận" },
                result.TopProducts.Select(x => new object?[] { x.Sku, x.Product, x.Units, x.Revenue, x.Cost, x.Profit }));
            WriteTable(wb, "Top ban chay", new[] { "SKU", "Sản phẩm", "Số lượng bán", "Doanh thu", "Giá vốn", "Lợi nhuận" },
                result.TopByUnits.Select(x => new object?[] { x.Sku, x.Product, x.Units, x.Revenue, x.Cost, x.Profit }));
            WriteTable(wb, "Top loi nhuan", new[] { "SKU", "Sản phẩm", "Số lượng bán", "Doanh thu", "Giá vốn", "Lợi nhuận" },
                result.TopByProfit.Select(x => new object?[] { x.Sku, x.Product, x.Units, x.Revenue, x.Cost, x.Profit }));
            WriteTable(wb, "Theo danh muc", new[] { "Danh mục", "Doanh thu", "Giá vốn", "Lợi nhuận", "Số lượng bán" },
                result.Categories.Select(x => new object?[] { x.Name, x.Revenue, x.Cost, x.Profit, x.Units }));
            WriteTable(wb, "Theo thuong hieu", new[] { "Thương hiệu", "Doanh thu", "Giá vốn", "Lợi nhuận", "Số lượng bán" },
                result.Brands.Select(x => new object?[] { x.Name, x.Revenue, x.Cost, x.Profit, x.Units }));
            WriteTable(wb, "Ton kho", new[] { "SKU", "Sản phẩm", "Tồn", "Giữ chỗ", "Khả dụng", "Ngày từ lần biến động gần nhất", "Giá trị tồn theo giá vốn", "Bán ra trong kỳ", "Chỉ số bán / tồn hiện tại" },
                result.Inventory.Select(x => new object?[] { x.Sku, x.Product, x.OnHand, x.Reserved, x.Available, x.DaysSinceLastMovement, x.StockValue, x.UnitsSold, x.SellThroughProxy }));
            WriteTable(wb, "AI nhap hang", new[] { "Số lần đề xuất", "Đã duyệt", "Chờ duyệt", "Đã từ chối/khác", "Số lượng được duyệt", "Tuần dự báo đối chiếu", "MAE", "WAPE %", "Ghi chú" },
                new[] { new object?[] { result.Ai.Total, result.Ai.Approved, result.Ai.Proposed, result.Ai.Other, result.Ai.ApprovedUnits, result.Ai.MatchedWeeks, result.Ai.Mae, result.Ai.Wape, "Thống kê phê duyệt và sai số dự báo thực tế; không chứng minh hiệu quả tài chính nhân quả." } });
            foreach (var sh in wb.Worksheets)
            {
                sh.SheetView.FreezeRows(sh.Name == "Tong quan" ? 2 : 1);
                sh.Columns().AdjustToContents(8, 48);
            }
            using var ms = new MemoryStream(); wb.SaveAs(ms);
            return Results.File(ms.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"STS_BaoCao_{range.Start:yyyyMMdd}_{range.End.AddDays(-1):yyyyMMdd}.xlsx");
        }).RequireAuthorization("AdminOnly");
    }

    public static (DateTime Start, DateTime End, string Group, string? Error) Validate(DateTime? from, DateTime? to, string? group)
    {
        var end = (to ?? DateTime.UtcNow.Date).Date.AddDays(1);
        var start = (from ?? end.AddDays(-90)).Date;
        var g = (group ?? "day").ToLowerInvariant();
        if (g is not ("day" or "month" or "year")) return (start, end, g, "group must be day, month or year");
        if (start >= end || (end - start).TotalDays > 3660 || end > DateTime.UtcNow.Date.AddDays(2))
            return (start, end, g, "Invalid date range (max 10 years, no future end date)");
        return (DateTime.SpecifyKind(start, DateTimeKind.Utc), DateTime.SpecifyKind(end, DateTimeKind.Utc), g, null);
    }

    public static string Period(DateTime dt, string group) => group switch
    {
        "year" => dt.ToString("yyyy"),
        "month" => dt.ToString("yyyy-MM"),
        _ => dt.ToString("yyyy-MM-dd")
    };

    public static async Task<AnalyticsResult> Build(StoreDb db, DateTime start, DateTime end, string group)
    {
        var length = end - start;
        var prior = start - length;
        // Explicitly only completed orders count toward realized revenue.
        var current = await db.Orders.AsNoTracking().Where(o => o.Status == "Completed" && o.CreatedAt >= start && o.CreatedAt < end)
            .Select(o => new { o.Id, o.CreatedAt, o.Total, Items = o.Items.Select(i => new { i.VariantId, i.SKU, i.Name, i.Quantity, i.UnitPrice, i.UnitCost }).ToList() }).ToListAsync();
        var previousRevenue = await db.Orders.AsNoTracking().Where(o => o.Status == "Completed" && o.CreatedAt >= prior && o.CreatedAt < start).SumAsync(o => (decimal?)o.Total) ?? 0;
        var rowItems = current.SelectMany(o => o.Items.Select(i => new SaleRow(o.Id, o.CreatedAt, i.VariantId, i.SKU, i.Name, i.Quantity, i.UnitPrice * i.Quantity, i.UnitCost * i.Quantity))).ToList();
        var revenue = current.Sum(o => o.Total);
        var cost = rowItems.Sum(x => x.Cost);
        // Aggregate costs once per order; avoid repeatedly scanning order rows for each time bucket.
        var costByOrder = rowItems.GroupBy(x => x.OrderId).ToDictionary(g => g.Key, g => g.Sum(x => x.Cost));
        var trend = current.GroupBy(o => Period(o.CreatedAt, group)).OrderBy(g => g.Key).Select(g =>
        {
            var rev = g.Sum(o => o.Total);
            var c = g.Sum(o => costByOrder.GetValueOrDefault(o.Id));
            return new TrendPoint(g.Key, rev, c, rev - c, g.Count());
        }).ToList();
        // Three independent rankings: top revenue is NOT necessarily top units or top profit.
        var products = rowItems.GroupBy(x => new { x.VariantId, x.Sku, x.Product })
            .Select(g => new ProductPoint(g.Key.Sku, g.Key.Product, g.Sum(x => x.Units), g.Sum(x => x.Revenue), g.Sum(x => x.Cost), g.Sum(x => x.Revenue - x.Cost))).ToList();
        var top = products.OrderByDescending(x => x.Revenue).ThenBy(x => x.Sku).Take(20).ToList();
        var topByUnits = products.OrderByDescending(x => x.Units).ThenByDescending(x => x.Revenue).Take(20).ToList();
        var topByProfit = products.OrderByDescending(x => x.Profit).ThenByDescending(x => x.Revenue).Take(20).ToList();
        var variants = await db.Variants.AsNoTracking().Include(v => v.Product).ThenInclude(p => p!.Category).Include(v => v.Inventory).ToListAsync();
        var map = variants.ToDictionary(x => x.Id);
        var categories = rowItems.GroupBy(x => map.TryGetValue(x.VariantId, out var v) ? (v.Product?.Category?.Name ?? "Chưa phân loại") : "Sản phẩm đã xóa").Select(g => new SegmentPoint(g.Key, g.Sum(x => x.Revenue), g.Sum(x => x.Cost), g.Sum(x => x.Revenue - x.Cost), g.Sum(x => x.Units))).OrderByDescending(x => x.Revenue).ToList();
        var brands = rowItems.GroupBy(x => map.TryGetValue(x.VariantId, out var v) ? (v.Product?.Brand ?? "Chưa xác định") : "Sản phẩm đã xóa").Select(g => new SegmentPoint(g.Key, g.Sum(x => x.Revenue), g.Sum(x => x.Cost), g.Sum(x => x.Revenue - x.Cost), g.Sum(x => x.Units))).OrderByDescending(x => x.Revenue).ToList();
        var movements = await db.StockMovements.AsNoTracking().GroupBy(x => x.VariantId).Select(g => new { VariantId = g.Key, Last = g.Max(x => x.AtUtc) }).ToListAsync();
        var last = movements.ToDictionary(x => x.VariantId, x => x.Last);
        var quantity = rowItems.GroupBy(x => x.VariantId).ToDictionary(g => g.Key, g => g.Sum(x => x.Units));
        var inventory = variants.Select(v =>
        {
            var onHand = v.Inventory?.OnHand ?? 0; var sold = quantity.GetValueOrDefault(v.Id);
            var age = last.TryGetValue(v.Id, out var stamp) ? (int?)Math.Max(0, (DateTime.UtcNow - stamp).TotalDays) : null;
            return new InventoryPoint(v.SKU, v.Product?.Name ?? "—", onHand, v.Inventory?.Reserved ?? 0, onHand - (v.Inventory?.Reserved ?? 0), age, v.Cost * onHand, sold, onHand > 0 ? Math.Round((decimal)sold / onHand, 3) : null);
        }).OrderByDescending(x => x.DaysSinceLastMovement ?? int.MaxValue).ToList();
        var suggestions = await db.Replenishments.AsNoTracking().ToListAsync();
        // Evaluate only forecasts whose entire week has elapsed and for which actual sales rows exist.
        // Missing weeks are unknown, not zero; stockouts are excluded from error statistics.
        var forecasts = await db.Forecasts.AsNoTracking().Where(x => x.WeekStart < end).ToListAsync();
        var historical = await db.DailySales.AsNoTracking().Where(x => x.DateUtc >= start && x.DateUtc < end).ToListAsync();
        var matched = forecasts.GroupBy(f => new { f.VariantId, f.WeekStart }).Select(g => g.OrderByDescending(f => f.RunId).First())
            .Where(f => f.WeekStart >= start && f.WeekStart.AddDays(7) <= DateTime.UtcNow.Date)
            .Select(f => new { f.PredictedUnits, Actual = historical.Where(h => h.VariantId == f.VariantId && h.DateUtc >= f.WeekStart && h.DateUtc < f.WeekStart.AddDays(7)).ToList() })
            .Where(x => x.Actual.Select(a => a.DateUtc.Date).Distinct().Count() == 7 && !x.Actual.Any(a => a.Stockout))
            .Select(x => new { x.PredictedUnits, ActualUnits = (double)x.Actual.Sum(a => a.Units) }).ToList();
        var absError = matched.Sum(x => Math.Abs(x.PredictedUnits - x.ActualUnits));
        var actualUnits = matched.Sum(x => x.ActualUnits);
        var ai = new AiPoint(suggestions.Count, suggestions.Count(x => x.Status == "Approved"), suggestions.Count(x => x.Status == "Proposed"), suggestions.Count(x => x.Status != "Approved" && x.Status != "Proposed"), suggestions.Where(x => x.Status == "Approved").Sum(x => x.SuggestedQty),
            matched.Count, matched.Count == 0 ? null : absError / matched.Count, actualUnits > 0 ? 100.0 * absError / actualUnits : null);
        return new AnalyticsResult(start, end, group, revenue, cost, revenue - cost, previousRevenue, previousRevenue == 0 ? null : (revenue - previousRevenue) / previousRevenue * 100m, trend, top, topByUnits, topByProfit, categories, brands, inventory, ai,
            "Revenue uses order CreatedAt UTC for completed orders; not the completion date. Inventory age means time since latest stock movement, not true FIFO lot age. Units sold / current on-hand is a proxy, NOT accounting inventory turnover. AI approval is not proof of realized lift.");
    }

    private static void AddHeader(IXLWorksheet sheet, string title)
    {
        sheet.Cell(1, 1).Value = title;
        sheet.Range(1, 1, 1, 7).Merge();
        sheet.Range(1, 1, 1, 7).Style.Fill.BackgroundColor = XLColor.FromHtml("#101A3F");
        sheet.Range(1, 1, 1, 7).Style.Font.FontColor = XLColor.White;
        sheet.Range(1, 1, 1, 7).Style.Font.Bold = true;
    }

    private static void WriteTable(XLWorkbook wb, string name, string[] headers, IEnumerable<object?[]> rows)
    {
        var sheet = wb.AddWorksheet(name);
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        var r = 2;
        foreach (var data in rows)
        {
            for (var i = 0; i < data.Length; i++)
            {
                switch (data[i])
                {
                    case string s: sheet.Cell(r, i + 1).Value = s; break;
                    case int n: sheet.Cell(r, i + 1).Value = n; break;
                    case long n: sheet.Cell(r, i + 1).Value = n; break;
                    case decimal n: sheet.Cell(r, i + 1).Value = n; break;
                    case double n: sheet.Cell(r, i + 1).Value = n; break;
                    case null: break;
                    default: sheet.Cell(r, i + 1).Value = data[i]!.ToString(); break;
                }
            }
            r++;
        }
        sheet.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#263F88");
        sheet.Range(1, 1, 1, headers.Length).Style.Font.FontColor = XLColor.White;
        sheet.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
        sheet.Range(1, 1, Math.Max(1, r - 1), headers.Length).SetAutoFilter();
    }
}

public record SaleRow(long OrderId, DateTime Date, int VariantId, string Sku, string Product, int Units, decimal Revenue, decimal Cost);
public record TrendPoint(string Period, decimal Revenue, decimal Cost, decimal Profit, int Orders);
public record ProductPoint(string Sku, string Product, int Units, decimal Revenue, decimal Cost, decimal Profit);
public record SegmentPoint(string Name, decimal Revenue, decimal Cost, decimal Profit, int Units);
public record InventoryPoint(string Sku, string Product, int OnHand, int Reserved, int Available, int? DaysSinceLastMovement, decimal StockValue, int UnitsSold, decimal? SellThroughProxy);
public record AiPoint(int Total, int Approved, int Proposed, int Other, int ApprovedUnits, int MatchedWeeks, double? Mae, double? Wape);
public record AnalyticsResult(DateTime From, DateTime ToExclusive, string Group, decimal Revenue, decimal Cost, decimal GrossProfit, decimal PreviousRevenue, decimal? RevenueChangePercent,
    List<TrendPoint> Trend, List<ProductPoint> TopProducts, List<ProductPoint> TopByUnits, List<ProductPoint> TopByProfit, List<SegmentPoint> Categories, List<SegmentPoint> Brands, List<InventoryPoint> Inventory, AiPoint Ai, string Methodology);
