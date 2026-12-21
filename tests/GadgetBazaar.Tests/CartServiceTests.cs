using GadgetBazaar.Services;
using Xunit;

namespace GadgetBazaar.Tests;

public class CartServiceTests
{
    [Fact]
    public async Task AddItem_CreatesCartAndCalculatesSubtotal()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct(price: 1500m, stock: 10);
        var cart = new CartService(test.Db);

        var error = await cart.AddItemAsync(user.Id, product.Id, 2);

        Assert.Null(error);
        var saved = await cart.GetCartAsync(user.Id);
        Assert.NotNull(saved);
        Assert.Equal(3000m, CartService.Subtotal(saved));
        Assert.Equal(2, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task AddItem_RejectsQuantityAboveStock()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct(stock: 3);
        var cart = new CartService(test.Db);

        var error = await cart.AddItemAsync(user.Id, product.Id, 4);

        Assert.NotNull(error);
        Assert.Contains("Only 3", error);
        Assert.Equal(0, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task AddItem_AccumulatesAndStillValidatesStock()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct(stock: 5);
        var cart = new CartService(test.Db);

        Assert.Null(await cart.AddItemAsync(user.Id, product.Id, 3));
        var error = await cart.AddItemAsync(user.Id, product.Id, 3); // 3 + 3 > 5

        Assert.NotNull(error);
        Assert.Equal(3, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task UpdateAndRemove_ChangeCartContents()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct(price: 1000m, stock: 10);
        var cart = new CartService(test.Db);
        await cart.AddItemAsync(user.Id, product.Id, 1);
        var item = (await cart.GetCartAsync(user.Id))!.Items.Single();

        Assert.Null(await cart.UpdateQuantityAsync(user.Id, item.Id, 4));
        Assert.Equal(4000m, CartService.Subtotal(await cart.GetCartAsync(user.Id)));

        var error = await cart.UpdateQuantityAsync(user.Id, item.Id, 99);
        Assert.NotNull(error);

        await cart.RemoveItemAsync(user.Id, item.Id);
        Assert.Equal(0, await cart.CountAsync(user.Id));
    }

    [Fact]
    public async Task ValidateStock_FlagsCartAboveAvailableStock()
    {
        using var test = new TestDb();
        var user = test.AddUser();
        var product = test.AddProduct(stock: 5);
        var cart = new CartService(test.Db);
        await cart.AddItemAsync(user.Id, product.Id, 5);

        product.StockQuantity = 2; // stock drops after item was added
        await test.Db.SaveChangesAsync();

        var errors = CartService.ValidateStock(await cart.GetCartAsync(user.Id));
        Assert.Single(errors);
        Assert.Contains("Only 2", errors[0]);
    }
}
