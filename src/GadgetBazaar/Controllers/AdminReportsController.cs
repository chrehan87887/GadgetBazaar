using System.Text;
using GadgetBazaar.Data;
using GadgetBazaar.Models;
using GadgetBazaar.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Controllers;

/// <summary>
/// Module 12 (admin side): sales report by date range, product-wise sales,
/// and order-status report. Cancelled orders are excluded from sales figures.
/// </summary>
[Authorize(Roles = DbSeeder.AdminRole)]
public class AdminReportsController : Controller
{
    private readonly ApplicationDbContext _db;
    public AdminReportsController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var vm = await BuildReportAsync(from, to);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ExportCsv(DateOnly? from, DateOnly? to)
    {
        var vm = await BuildReportAsync(from, to);
        var sb = new StringBuilder();
        sb.AppendLine("OrderNumber,PlacedAt,Customer,Status,Subtotal,DeliveryFee,TotalAmount,PaymentStatus");
        foreach (var o in vm.Orders)
        {
            sb.AppendLine(string.Join(",",
                o.OrderNumber,
                o.PlacedAt.ToString("yyyy-MM-dd HH:mm"),
                $"\"{o.ShippingName.Replace("\"", "\"\"")}\"",
                o.Status,
                o.Subtotal.ToString("0.00"),
                o.DeliveryFee.ToString("0.00"),
                o.TotalAmount.ToString("0.00"),
                o.Payment?.Status.ToString() ?? ""));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv",
            $"gadgetbazaar-sales-{vm.From:yyyyMMdd}-{vm.To:yyyyMMdd}.csv");
    }

    private async Task<SalesReportViewModel> BuildReportAsync(DateOnly? from, DateOnly? to)
    {
        var toDate = to ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = from ?? toDate.AddDays(-30);
        if (fromDate > toDate) (fromDate, toDate) = (toDate, fromDate);
        var fromUtc = fromDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var toUtc = toDate.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var ordersInRange = await _db.Orders
            .Include(o => o.User).Include(o => o.Items).Include(o => o.Payment)
            .Where(o => o.PlacedAt >= fromUtc && o.PlacedAt < toUtc)
            .OrderByDescending(o => o.PlacedAt)
            .ToListAsync();

        var salesOrders = ordersInRange.Where(o => o.Status != OrderStatus.Cancelled).ToList();

        var productSales = salesOrders
            .SelectMany(o => o.Items)
            .GroupBy(i => i.ProductName)
            .Select(g => new ProductSalesRow
            {
                ProductName = g.Key,
                UnitsSold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.LineTotal)
            })
            .OrderByDescending(r => r.Revenue)
            .ToList();

        var statusRows = Enum.GetValues<OrderStatus>()
            .Select(s => new StatusReportRow
            {
                Status = s,
                OrderCount = ordersInRange.Count(o => o.Status == s),
                TotalAmount = ordersInRange.Where(o => o.Status == s).Sum(o => o.TotalAmount)
            })
            .ToList();

        return new SalesReportViewModel
        {
            From = fromDate,
            To = toDate,
            OrderCount = salesOrders.Count,
            GrossSales = salesOrders.Sum(o => o.TotalAmount),
            DeliveryFees = salesOrders.Sum(o => o.DeliveryFee),
            Orders = ordersInRange,
            ProductSales = productSales,
            StatusRows = statusRows
        };
    }
}
