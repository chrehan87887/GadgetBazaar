using GadgetBazaar.Models;

namespace GadgetBazaar.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public decimal TotalSales { get; set; }
    public int PendingOrders { get; set; }
    public int LowStockProducts { get; set; }
    public List<Order> RecentOrders { get; set; } = new();
    public List<Product> LowStock { get; set; } = new();
}

public class CustomerListItem
{
    public ApplicationUser User { get; set; } = null!;
    public int OrderCount { get; set; }
    public decimal TotalSpent { get; set; }
    public bool IsLockedOut { get; set; }
}

public class SalesReportViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int OrderCount { get; set; }
    public decimal GrossSales { get; set; }
    public decimal DeliveryFees { get; set; }
    public List<Order> Orders { get; set; } = new();
    public List<ProductSalesRow> ProductSales { get; set; } = new();
    public List<StatusReportRow> StatusRows { get; set; } = new();
}

public class ProductSalesRow
{
    public string ProductName { get; set; } = string.Empty;
    public int UnitsSold { get; set; }
    public decimal Revenue { get; set; }
}

public class StatusReportRow
{
    public OrderStatus Status { get; set; }
    public int OrderCount { get; set; }
    public decimal TotalAmount { get; set; }
}
