using GadgetBazaar.Models;
using GadgetBazaar.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GadgetBazaar.Tests;

public class ReviewServiceTests
{
    private static async Task DeliverProductAsync(TestDb test, string userId, int addressId, Product product)
    {
        var cart = new CartService(test.Db);
        var orders = new OrderService(test.Db, cart);
        await cart.AddItemAsync(userId, product.Id, 1);
        var (order, _) = await orders.PlaceOrderAsync(userId, addressId);
        await orders.UpdateStatusAsync(order!.Id, OrderStatus.Delivered);
    }

    [Fact]
    public async Task Review_RequiresDeliveredPurchase()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct();
        var reviews = new ReviewService(test.Db);

        Assert.False(await reviews.CanReviewAsync(user.Id, product.Id));
        var error = await reviews.UpsertReviewAsync(user.Id, product.Id, 5, "Great", "Loved it");
        Assert.NotNull(error);
        Assert.Equal(0, await test.Db.Reviews.CountAsync());
    }

    [Fact]
    public async Task Review_AfterDelivery_CanBeCreatedThenEdited_NotDuplicated()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 6000m, stock: 5);
        await DeliverProductAsync(test, user.Id, address.Id, product);
        var reviews = new ReviewService(test.Db);

        Assert.True(await reviews.CanReviewAsync(user.Id, product.Id));
        Assert.Null(await reviews.UpsertReviewAsync(user.Id, product.Id, 4, "Good", "Works well"));
        Assert.Null(await reviews.UpsertReviewAsync(user.Id, product.Id, 5, "Excellent", "Even better now"));

        var saved = await test.Db.Reviews.SingleAsync(); // still one review
        Assert.Equal(5, saved.Rating);
        Assert.Equal("Excellent", saved.Title);
    }

    [Fact]
    public async Task Review_RejectsInvalidRating()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var address = test.AddAddress(user.Id);
        var product = test.AddProduct(price: 6000m, stock: 5);
        await DeliverProductAsync(test, user.Id, address.Id, product);
        var reviews = new ReviewService(test.Db);

        Assert.NotNull(await reviews.UpsertReviewAsync(user.Id, product.Id, 6, null, "Too many stars"));
        Assert.NotNull(await reviews.UpsertReviewAsync(user.Id, product.Id, 0, null, "No stars"));
    }
}
