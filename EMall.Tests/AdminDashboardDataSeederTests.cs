using EMall.Data.EntityModels;
using EMall.Data.SeedData;
using Microsoft.EntityFrameworkCore;

namespace EMall.Tests;

[TestFixture]
public sealed class AdminDashboardDataSeederTests
{
    [Test]
    public async Task SeedAsync_CreatesDemoProductsOrdersAndLinksThemIdempotently()
    {
        await using var database = new RepositoryTestDatabase();
        await database.InitializeAsync();

        await AdminDashboardDataSeeder.SeedAsync(database.Context);

        var firstRunProducts = await database.Context.Products
            .Where(product => product.ProductName == "Lenovo IdeaPad Slim 5" || product.ProductName == "Acer Aspire 5 A515")
            .Include(product => product.Images)
            .ToListAsync();
        var firstRunOrderCount = await database.Context.Orders.CountAsync();
        var firstRunOrderProductCount = await database.Context.OrderProducts.CountAsync();
        var linkedProductsForSeedOrders = await database.Context.OrderProducts
            .Where(item => item.OrderId >= 1 && item.OrderId <= 3)
            .CountAsync();
        var demoOrderCount = await database.Context.Orders.CountAsync(order => order.CustomerEmail.StartsWith("demo.order."));

        await AdminDashboardDataSeeder.SeedAsync(database.Context);

        var secondRunOrderCount = await database.Context.Orders.CountAsync();
        var secondRunOrderProductCount = await database.Context.OrderProducts.CountAsync();
        var product = firstRunProducts.Single(item => item.ProductName == "Lenovo IdeaPad Slim 5");

        Assert.Multiple(() =>
        {
            Assert.That(firstRunProducts, Has.Count.EqualTo(2));
            Assert.That(product.Images, Has.Count.EqualTo(5));
            Assert.That(product.Claims, Has.Count.EqualTo(8));
            Assert.That(linkedProductsForSeedOrders, Is.EqualTo(12));
            Assert.That(demoOrderCount, Is.EqualTo(20));
            Assert.That(secondRunOrderCount, Is.EqualTo(firstRunOrderCount));
            Assert.That(secondRunOrderProductCount, Is.EqualTo(firstRunOrderProductCount));
        });
    }
}
