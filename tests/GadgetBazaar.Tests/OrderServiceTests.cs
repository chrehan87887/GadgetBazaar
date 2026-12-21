using GadgetBazaar.Models;
using GadgetBazaar.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GadgetBazaar.Tests;

public class OrderServiceTests
{
    private static (CartService Cart, OrderService Orders) Services(TestDb test)
    {
        var cart = new CartService(test.Db);
        return (cart, new OrderService(test.Db, cart));
    }

    [Fact]
    public async Task PlaceOrder_DecrementsStockCreatesPaymentAndClearsCart()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 2000m, stock: 10);
        var (cart, orders) = Services(test);
        await cart.AddItemAsync(user.Id, product.Id, 2); // subtotal 4000 -> delivery 250

        var (order, errors) = await orders.PlaceOrderAsync(user.Id, address.Id);

        Assert.Empty(errors);
        Assert.NotNull(order);
        Assert.StartsWith("GB-", order!.OrderNumber);
        Assert.Equal(4000m, order.Subtotal);
        Assert.Equal(250m, order.DeliveryFee);
        Assert.Equal(4250m, order.TotalAmount);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(PaymentMethod.CashOnDelivery, order.Payment!.Method);
        Assert.Equal(PaymentStatus.Pending, order.Payment.Status);
        Assert.Equal(8, (await test.Db.Products.FindAsync(product.Id))!.StockQuantity);
        Assert.Equal(0, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task PlaceOrder_FreeDeliveryAtOrAbove5000()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 5499m, stock: 5);
        var (cart, orders) = Services(test);
        await cart.AddItemAsync(user.Id, product.Id, 1);

        var (order, _) = await orders.PlaceOrderAsync(user.Id, address.Id);

        Assert.NotNull(order);
        Assert.Equal(0m, order!.DeliveryFee);
        Assert.Equal(5499m, order.TotalAmount);
    }

    [Fact]
    public async Task PlaceOrder_RejectsWhenStockIsInsufficient()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(stock: 5);
        var (cart, orders) = Services(test);
        await cart.AddItemAsync(user.Id, product.Id, 5);
        product.StockQuantity = 1;
        await test.Db.SaveChangesAsync();

        var (order, errors) = await orders.PlaceOrderAsync(user.Id, address.Id);

        Assert.Null(order);
        Assert.NotEmpty(errors);
        Assert.Equal(0, await test.Db.Orders.CountAsync());
    }

    [Fact]
    public async Task CancelOrder_RestoresStockExactlyOnce()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 1000m, stock: 10);
        var (cart, orders) = Services(test);
        await cart.AddItemAsync(user.Id, product.Id, 3);
        var (order, _) = await orders.PlaceOrderAsync(user.Id, address.Id);
        Assert.Equal(7, (await test.Db.Products.FindAsync(product.Id))!.StockQuantity);

        Assert.Null(await orders.UpdateStatusAsync(order!.Id, OrderStatus.Cancelled));
        Assert.Equal(10, (await test.Db.Products.FindAsync(product.Id))!.StockQuantity);

        // Cancelling again must not add the stock a second time.
        Assert.Null(await orders.UpdateStatusAsync(order.Id, OrderStatus.Cancelled));
        Assert.Equal(10, (await test.Db.Products.FindAsync(product.Id))!.StockQuantity);

        var saved = await test.Db.Orders.Include(o => o.Payment).SingleAsync();
        Assert.Equal(PaymentStatus.Cancelled, saved.Payment!.Status);
    }

    [Fact]
    public async Task DeliveredOrder_MarksCodPaymentAsPaid_AndCannotChangeStatus()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 6000m, stock: 5);
        var (cart, orders) = Services(test);
        await cart.AddItemAsync(user.Id, product.Id, 1);
        var (order, _) = await orders.PlaceOrderAsync(user.Id, address.Id);

        Assert.Null(await orders.UpdateStatusAsync(order!.Id, OrderStatus.Delivered));
        var saved = await test.Db.Orders.Include(o => o.Payment).SingleAsync();
        Assert.Equal(PaymentStatus.Paid, saved.Payment!.Status);
        Assert.NotNull(saved.Payment.PaidAt);

        var error = await orders.UpdateStatusAsync(order.Id, OrderStatus.Pending);
        Assert.NotNull(error);
    }

    [Fact]
    public void OrderNumbers_AreUniqueAndFormatted()
    {
        var numbers = Enumerable.Range(0, 500)
            .Select(_ => OrderService.GenerateOrderNumber(DateTime.UtcNow))
            .ToList();
        Assert.Equal(500, numbers.Distinct().Count());
        Assert.All(numbers, n => Assert.Matches(@"^GB-\d{8}-[A-Z0-9]{6}$", n));
    }
}
