using GadgetBazaar.Data;
using GadgetBazaar.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GadgetBazaar.Tests;

/// <summary>
/// Each test gets its own in-memory SQLite database (kept alive by an open
/// connection) so service logic runs against a real EF Core model, including
/// unique indexes and check constraints. Production uses SQL Server.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public ApplicationDbContext Db { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;
        Db = new ApplicationDbContext(options);
        Db.Database.EnsureCreated();
    }

    public ApplicationUser AddUser(string email = "buyer@test.pk")
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = "Test Buyer" };
        Db.Users.Add(user);
        Db.SaveChanges();
        return user;
    }

    public Product AddProduct(string name = "Test Earbuds", decimal price = 3000m, int stock = 10, string sku = "GB-TST-001")
    {
        var category = Db.Categories.FirstOrDefault() ?? new Category { Name = "Audio" };
        if (category.Id == 0) { Db.Categories.Add(category); Db.SaveChanges(); }
        var product = new Product
        {
            Name = name, Sku = sku, Description = "Test product",
            Price = price, StockQuantity = stock, CategoryId = category.Id, IsActive = true
        };
        Db.Products.Add(product);
        Db.SaveChanges();
        return product;
    }

    public Address AddAddress(string userId)
    {
        var address = new Address
        {
            UserId = userId, FullName = "Test Buyer", Phone = "0300-1234567",
            StreetAddress = "House 1, Street 2", City = "Lahore", IsDefault = true
        };
        Db.Addresses.Add(address);
        Db.SaveChanges();
        return address;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
