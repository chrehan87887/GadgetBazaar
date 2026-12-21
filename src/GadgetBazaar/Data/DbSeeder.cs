using GadgetBazaar.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Data;

/// <summary>
/// Creates roles, the demo admin/customer accounts and starter catalogue data
/// the first time the app runs against an empty database. Seeded passwords come
/// from configuration (Seed:AdminPassword / Seed:CustomerPassword) and MUST be
/// changed before any real deployment.
/// </summary>
public static class DbSeeder
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var role in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        var admin = await EnsureUserAsync(userManager,
            config["Seed:AdminEmail"] ?? "admin@gadgetbazaar.pk",
            config["Seed:AdminPassword"] ?? "Admin@123",
            "Store Admin", AdminRole, db);

        var customer = await EnsureUserAsync(userManager,
            config["Seed:CustomerEmail"] ?? "customer@gadgetbazaar.pk",
            config["Seed:CustomerPassword"] ?? "Customer@123",
            "Demo Customer", CustomerRole, db);

        if (await db.Categories.AnyAsync()) return; // catalogue already seeded

        var categories = new[]
        {
            new Category { Name = "Chargers & Cables", Description = "Fast chargers, braided cables and adapters." },
            new Category { Name = "Audio", Description = "Earbuds, neckbands and speakers." },
            new Category { Name = "Cases & Protection", Description = "Phone cases, tempered glass and covers." },
            new Category { Name = "Power Banks", Description = "Portable power for travel and load-shedding." },
            new Category { Name = "Smart Gadgets", Description = "Smart watches, stands, holders and more." }
        };
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();

        Product P(string name, string sku, string desc, decimal price, decimal? old, int stock, int cat, string img) => new()
        {
            Name = name, Sku = sku, Description = desc, Price = price, CompareAtPrice = old,
            StockQuantity = stock, CategoryId = categories[cat].Id, IsActive = true,
            ImageUrl = $"/images/products/{img}.svg"
        };

        var products = new[]
        {
            P("65W GaN Fast Charger (Dual USB-C)", "GB-CHG-001", "Charge a phone and laptop together. GaN technology keeps it small and cool, with PPS fast-charge support for Samsung, iPhone and laptops.", 4499, 5999, 40, 0, "charger"),
            P("Braided USB-C to USB-C Cable 100W (1.5m)", "GB-CAB-002", "Nylon-braided 100W cable rated for 30,000 bends. Fast charging plus 480Mbps data transfer.", 999, 1499, 120, 0, "cable"),
            P("Wireless Earbuds Pro with ENC Mic", "GB-AUD-003", "Bluetooth 5.3 earbuds with environmental noise cancellation for calls, 32-hour total playtime and IPX5 splash resistance.", 5499, 7999, 35, 1, "earbuds"),
            P("Bluetooth Neckband 60-Hour Playtime", "GB-AUD-004", "Magnetic earbuds, 60-hour battery and fast charge: 10 minutes gives 10 hours of music. Ideal for long commutes.", 2999, 3999, 50, 1, "neckband"),
            P("Shockproof Armor Phone Case", "GB-CAS-005", "Military-grade drop protection with raised camera edges and a grippy matte finish. Available for popular Samsung, iPhone and Xiaomi models.", 1299, 1999, 80, 2, "case"),
            P("9H Tempered Glass Screen Protector", "GB-CAS-006", "9H hardness tempered glass with oleophobic coating and an easy-install alignment frame. Bubble-free in seconds.", 599, 999, 200, 2, "glass"),
            P("20000mAh Power Bank 22.5W Fast Charge", "GB-PWR-007", "Charges three devices at once, 22.5W two-way fast charging and a digital battery display. Full phone charge about four times.", 5999, 7499, 30, 3, "powerbank"),
            P("10000mAh Slim Power Bank (Pocket Size)", "GB-PWR-008", "Slim aluminium body that fits in a pocket, USB-C in/out and 18W fast charging for everyday backup.", 3499, 4499, 45, 3, "powerbank-slim"),
            P("Smart Watch AMOLED with BT Calling", "GB-SMT-009", "1.43-inch AMOLED display, Bluetooth calling, heart-rate and SpO2 tracking, 120+ sport modes and 7-day battery.", 8999, 12999, 25, 4, "watch"),
            P("Car Phone Holder (Dashboard + Vent)", "GB-SMT-010", "One-hand auto-lock holder with strong suction and vent clip options. Fits phones from 4.7 to 7 inches.", 1499, 2199, 60, 4, "holder"),
            P("3-in-1 Magnetic Wireless Charger Stand", "GB-CHG-011", "Charge phone, watch and earbuds together on one magnetic stand. 15W wireless fast charging with a foldable travel design.", 6499, 8499, 20, 0, "wireless"),
            P("Portable Bluetooth Speaker 20W Waterproof", "GB-AUD-012", "Room-filling 20W sound, deep bass mode, IPX7 waterproofing and 18-hour playtime for home and trips.", 6999, 9999, 18, 1, "speaker")
        };
        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        // Demo address + a delivered order so reviews/reports work immediately.
        if (customer is not null && !await db.Addresses.AnyAsync(a => a.UserId == customer.Id))
        {
            var address = new Address
            {
                UserId = customer.Id, FullName = "Demo Customer", Phone = "0300-1234567",
                StreetAddress = "House 12, Street 4, Gulberg III", City = "Lahore",
                Province = "Punjab", PostalCode = "54000", IsDefault = true
            };
            db.Addresses.Add(address);
            await db.SaveChangesAsync();

            var earbuds = products[2];
            var cable = products[1];
            var subtotal = earbuds.Price + cable.Price;
            var delivered = new Order
            {
                OrderNumber = "GB-DEMO-0001",
                UserId = customer.Id,
                AddressId = address.Id,
                ShippingName = address.FullName, ShippingPhone = address.Phone,
                ShippingAddress = address.StreetAddress, ShippingCity = address.City,
                Status = OrderStatus.Delivered,
                Subtotal = subtotal, DeliveryFee = 0, TotalAmount = subtotal,
                PlacedAt = DateTime.UtcNow.AddDays(-6), UpdatedAt = DateTime.UtcNow.AddDays(-4)
            };
            delivered.Items.Add(new OrderItem { ProductId = earbuds.Id, ProductName = earbuds.Name, UnitPrice = earbuds.Price, Quantity = 1, LineTotal = earbuds.Price });
            delivered.Items.Add(new OrderItem { ProductId = cable.Id, ProductName = cable.Name, UnitPrice = cable.Price, Quantity = 1, LineTotal = cable.Price });
            delivered.Payment = new Payment { Method = PaymentMethod.CashOnDelivery, Status = PaymentStatus.Paid, Amount = subtotal, PaidAt = DateTime.UtcNow.AddDays(-4) };
            db.Orders.Add(delivered);

            var powerBank = products[6];
            var pending = new Order
            {
                OrderNumber = "GB-DEMO-0002",
                UserId = customer.Id,
                AddressId = address.Id,
                ShippingName = address.FullName, ShippingPhone = address.Phone,
                ShippingAddress = address.StreetAddress, ShippingCity = address.City,
                Status = OrderStatus.Pending,
                Subtotal = powerBank.Price, DeliveryFee = 0, TotalAmount = powerBank.Price,
                PlacedAt = DateTime.UtcNow.AddHours(-5), UpdatedAt = DateTime.UtcNow.AddHours(-5)
            };
            pending.Items.Add(new OrderItem { ProductId = powerBank.Id, ProductName = powerBank.Name, UnitPrice = powerBank.Price, Quantity = 1, LineTotal = powerBank.Price });
            pending.Payment = new Payment { Method = PaymentMethod.CashOnDelivery, Status = PaymentStatus.Pending, Amount = powerBank.Price };
            db.Orders.Add(pending);
            await db.SaveChangesAsync();
        }
        _ = admin;
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, string email, string password,
        string fullName, string role, ApplicationDbContext db)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email, Email = email, FullName = fullName, EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded) return null;
        }
        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);
        if (!await db.CustomerProfiles.AnyAsync(p => p.UserId == user.Id))
        {
            db.CustomerProfiles.Add(new CustomerProfile { UserId = user.Id, FullName = fullName });
            await db.SaveChangesAsync();
        }
        return user;
    }
}
