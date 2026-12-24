using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EMall.Tests;

[TestFixture]
public sealed class OrderRepositoryTests
{
    private RepositoryTestDatabase _database = null!;
    private OrderRepository _repository = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new RepositoryTestDatabase();
        await _database.InitializeAsync();
        _repository = new OrderRepository(_database.Context);
    }

    [TearDown]
    public async Task TearDown() => await _database.DisposeAsync();

    [Test]
    public async Task FindOrderWithProductsByIdAsync_LoadsProductsImagesAndCategory()
    {
        var product = await AddProductAsync("Order detail product", 12.5);
        var order = CreateOrder("details@example.test");
        order.OrderProducts = [new OrderProduct { ProductId = product.ProductId, Quantity = 2 }];
        _database.Context.Orders.Add(order);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();

        var result = await _repository.FindOrderWithProductsByIdAsync(order.OrderId);

        Assert.Multiple(() =>
        {
            Assert.That(result.CustomerEmail, Is.EqualTo("details@example.test"));
            Assert.That(result.OrderProducts, Has.Count.EqualTo(1));
            Assert.That(result.OrderProducts!.Single().Product?.ProductName, Is.EqualTo("Order detail product"));
            Assert.That(result.OrderProducts.Single().Product?.Images.Single().ImageUrl, Is.EqualTo("/order.jpg"));
            Assert.That(result.OrderProducts.Single().Product?.Category?.CategoryName, Is.EqualTo("Order detail product category"));
        });
    }

    [Test]
    public void FindOrderWithProductsByIdAsync_MissingOrder_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.FindOrderWithProductsByIdAsync(-1));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }

    [Test]
    public async Task CreateFromCartAsync_EmptyCart_ReturnsNullWithoutCreatingOrder()
    {
        var result = await _repository.CreateFromCartAsync("empty-cart", "Test", "empty@example.test", "123 Main St", "cash");

        Assert.That(result, Is.Null);
        Assert.That(await _database.Context.Orders.AnyAsync(order => order.CustomerEmail == "empty@example.test"), Is.False);
    }

    [Test]
    public async Task CreateFromCartAsync_CreatesOrderFromCartAndClearsCart()
    {
        var firstProduct = await AddProductAsync("Checkout one", 10.25);
        var secondProduct = await AddProductAsync("Checkout two", 4.5);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "checkout-cart", ProductId = firstProduct.ProductId, Product = firstProduct, Quantity = 2 },
            new CartItem { OwnerId = "checkout-cart", ProductId = secondProduct.ProductId, Product = secondProduct, Quantity = 3 },
            new CartItem { OwnerId = "another-cart", ProductId = firstProduct.ProductId, Product = firstProduct, Quantity = 1 });
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();

        var orderId = await _repository.CreateFromCartAsync(
            "checkout-cart", "Checkout Customer", "checkout@example.test", "42 Test Street", "bank-transfer");

        var savedOrder = await _database.Context.Orders
            .Include(order => order.OrderProducts)
            .SingleAsync(order => order.OrderId == orderId);
        var remainingCart = await _database.Context.CartItems.ToListAsync();
        var firstStock = await _database.Context.Products
            .Where(product => product.ProductId == firstProduct.ProductId)
            .Select(product => product.StockQuantity)
            .SingleAsync();
        var secondStock = await _database.Context.Products
            .Where(product => product.ProductId == secondProduct.ProductId)
            .Select(product => product.StockQuantity)
            .SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(orderId, Is.GreaterThan(0));
            Assert.That(savedOrder.CustomerName, Is.EqualTo("Checkout Customer"));
            Assert.That(savedOrder.CustomerEmail, Is.EqualTo("checkout@example.test"));
            Assert.That(savedOrder.AddressForShipping, Is.EqualTo("42 Test Street"));
            Assert.That(savedOrder.PaymentMethod, Is.EqualTo("bank-transfer"));
            Assert.That(savedOrder.Status, Is.EqualTo("Processing"));
            Assert.That(savedOrder.TotalPrice, Is.EqualTo(34m));
            Assert.That(savedOrder.OrderProducts, Has.Count.EqualTo(2));
            Assert.That(firstStock, Is.EqualTo(18));
            Assert.That(secondStock, Is.EqualTo(17));
            Assert.That(remainingCart, Has.Count.EqualTo(1));
            Assert.That(remainingCart.Single().OwnerId, Is.EqualTo("another-cart"));
        });
    }

    [Test]
    public async Task CreateFromCartAsync_InsufficientStock_DoesNotCreateOrderOrClearCart()
    {
        var product = await AddProductAsync("Insufficient stock", 10);
        product.StockQuantity = 1;
        _database.Context.CartItems.Add(new CartItem
        {
            OwnerId = "stock-cart",
            ProductId = product.ProductId,
            Product = product,
            Quantity = 2
        });
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();

        var orderId = await _repository.CreateFromCartAsync(
            "stock-cart", "Stock Customer", "stock@example.test", "42 Test Street", "cash");

        Assert.Multiple(() =>
        {
            Assert.That(orderId, Is.Null);
            Assert.That(_database.Context.Orders.Any(order => order.CustomerEmail == "stock@example.test"), Is.False);
            Assert.That(_database.Context.CartItems.Single(item => item.OwnerId == "stock-cart").Quantity, Is.EqualTo(2));
            Assert.That(_database.Context.Products.Single(item => item.ProductId == product.ProductId).StockQuantity, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task UpdateOrderAsync_UpdatesEditableFields()
    {
        var order = CreateOrder("before@example.test");
        _database.Context.Orders.Add(order);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();

        var updated = await _repository.UpdateOrderAsync(new Order
        {
            OrderId = order.OrderId,
            CustomerName = "Updated Customer",
            CustomerEmail = "after@example.test",
            AddressForShipping = "Updated address",
            Status = "Shipped",
            CreatedOn = new DateTime(2026, 8, 15),
            TotalPrice = 999,
            PaymentMethod = "paypal"
        });
        var saved = await _database.Context.Orders.AsNoTracking().SingleAsync(item => item.OrderId == order.OrderId);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.True);
            Assert.That(saved.CustomerName, Is.EqualTo("Updated Customer"));
            Assert.That(saved.CustomerEmail, Is.EqualTo("after@example.test"));
            Assert.That(saved.AddressForShipping, Is.EqualTo("Updated address"));
            Assert.That(saved.Status, Is.EqualTo("Shipped"));
            Assert.That(saved.TotalPrice, Is.EqualTo(order.TotalPrice));
            Assert.That(saved.PaymentMethod, Is.EqualTo(order.PaymentMethod));
        });
    }

    [Test]
    public void UpdateOrderAsync_NullOrder_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.UpdateOrderAsync(null!));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }

    [Test]
    public void UpdateOrderAsync_MissingOrder_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.UpdateOrderAsync(new Order
        {
            OrderId = -1,
            CustomerName = "Missing",
            CustomerEmail = "missing@example.test",
            AddressForShipping = "Missing address",
            Status = "Pending",
            CreatedOn = DateTime.UnixEpoch,
            TotalPrice = 1
        }));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }

    private async Task<Product> AddProductAsync(string name, double price)
    {
        var product = new Product
        {
            ProductName = name,
            Price = price,
            StockQuantity = 20,
            Category = new Category
            {
                CategoryName = $"{name} category",
                CategoryDescription = "Category description",
                Icon = "bi-box",
                Color = "#123456"
            },
            Images = [new ProductImage { ImageUrl = "/order.jpg", DisplayOrder = 1 }]
        };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();
        return product;
    }

    private static Order CreateOrder(string email) => new()
    {
        CustomerName = "Test customer",
        CustomerEmail = email,
        AddressForShipping = "1 Test Street",
        PaymentMethod = "cash",
        Status = "Pending",
        CreatedOn = new DateTime(2026, 1, 1),
        TotalPrice = 25
    };
}
