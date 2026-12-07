using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;
using EMall.Data.Repositories.Interfaces.Base;

namespace EMall.Tests;

[TestFixture]
public sealed class OrderServiceTests
{
    private RecordingOrderRepository _repository = null!;
    private OrderService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new RecordingOrderRepository();
        _service = new OrderService(_repository, TestMapper.Create());
        _repository.Orders =
        [
            CreateOrder(3, "Zed", new DateTime(2026, 3, 1), 30, "Shipped"),
            CreateOrder(1, "Amy", new DateTime(2026, 1, 1), 10, "Pending"),
            CreateOrder(2, "Bob", new DateTime(2026, 2, 1), 20, "Delivered")
        ];
    }

    [TestCase("number", "asc", new[] { 1, 2, 3 })]
    [TestCase("number", "desc", new[] { 3, 2, 1 })]
    [TestCase("customer", "asc", new[] { 1, 2, 3 })]
    [TestCase("customer", "desc", new[] { 3, 2, 1 })]
    [TestCase("date", "asc", new[] { 1, 2, 3 })]
    [TestCase("date", "desc", new[] { 3, 2, 1 })]
    [TestCase("total", "asc", new[] { 1, 2, 3 })]
    [TestCase("total", "desc", new[] { 3, 2, 1 })]
    [TestCase("status", "asc", new[] { 2, 1, 3 })]
    [TestCase("status", "desc", new[] { 3, 1, 2 })]
    public async Task GetAllOrders_SortsByRequestedKeyAndDirection(string sortBy, string sortDirection, int[] expectedIds)
    {
        var orders = (await _service.GetAllOrders(sortBy, sortDirection)).ToList();

        Assert.That(orders.Select(order => order.OrderId), Is.EqualTo(expectedIds));
    }

    [Test]
    public async Task GetAllOrders_MissingSortOptions_DefaultsToAscendingDate()
    {
        var orders = (await _service.GetAllOrders(null, null)).ToList();

        Assert.That(orders.Select(order => order.OrderId), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void GetAllOrders_UnknownSortKey_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.GetAllOrders("unknown", "asc"));
    }

    [Test]
    public void GetAllOrders_UnknownDirection_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.GetAllOrders("date", "sideways"));
    }

    [TestCase(null)]
    [TestCase(0)]
    [TestCase(-1)]
    public void FindOrderById_InvalidId_ThrowsAndDoesNotCallRepository(int? id)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.FindOrderById(id));
        Assert.That(_repository.FindCalls, Is.Zero);
    }

    [Test]
    public async Task FindOrderById_MapsOrderAndItsProducts()
    {
        _repository.OrderDetails = CreateOrder(5, "Customer", new DateTime(2026, 4, 1), 15, "Processing");
        _repository.OrderDetails.OrderProducts =
        [
            new OrderProduct
            {
                OrderId = 5,
                ProductId = 42,
                Quantity = 3,
                Product = new Product { ProductId = 42, ProductName = "Mouse", Price = 5 }
            }
        ];

        var order = await _service.FindOrderById(5);

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastFoundId, Is.EqualTo(5));
            Assert.That(order.CustomerName, Is.EqualTo("Customer"));
            Assert.That(order.Products, Has.Count.EqualTo(1));
            Assert.That(order.Products![0].ProductId, Is.EqualTo(42));
            Assert.That(order.Products[0].Quantity, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task CreateFromCart_ForwardsCheckoutDataAndReturnsOrderId()
    {
        _repository.CreatedOrderId = 81;

        var result = await _service.CreateFromCart("cart-owner", "Taylor", "taylor@example.test", "1 Main St", "cash");

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.EqualTo(81));
            Assert.That(_repository.LastCartOwnerId, Is.EqualTo("cart-owner"));
            Assert.That(_repository.LastCustomerName, Is.EqualTo("Taylor"));
            Assert.That(_repository.LastCustomerEmail, Is.EqualTo("taylor@example.test"));
            Assert.That(_repository.LastShippingAddress, Is.EqualTo("1 Main St"));
            Assert.That(_repository.LastPaymentMethod, Is.EqualTo("cash"));
        });
    }

    [Test]
    public void UpdateOrder_NullModel_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.UpdateOrder(null!));
        Assert.That(_repository.UpdateCalls, Is.Zero);
    }

    [Test]
    public async Task UpdateOrder_MapsModelAndReturnsRepositoryResult()
    {
        _repository.UpdateResult = true;
        var input = new OrderServiceModel
        {
            OrderId = 7,
            CustomerName = "Jordan",
            CustomerEmail = "jordan@example.test",
            AddressForShipping = "2 Oak St",
            PaymentMethod = "epay",
            Status = "Processing",
            CreatedOn = new DateTime(2026, 5, 1),
            TotalPrice = 19.25m
        };

        var result = await _service.UpdateOrder(input);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_repository.UpdatedOrder!.OrderId, Is.EqualTo(7));
            Assert.That(_repository.UpdatedOrder.CustomerName, Is.EqualTo("Jordan"));
            Assert.That(_repository.UpdateCalls, Is.EqualTo(1));
        });
    }

    private static Order CreateOrder(int id, string name, DateTime date, decimal total, string status) => new()
    {
        OrderId = id,
        CustomerName = name,
        CustomerEmail = $"{name.ToLowerInvariant()}@example.test",
        AddressForShipping = "Address",
        PaymentMethod = "cash",
        Status = status,
        CreatedOn = date,
        TotalPrice = total
    };

    private sealed class RecordingOrderRepository : IOrderRepository
    {
        public IEnumerable<Order> Orders { get; set; } = [];
        public Order OrderDetails { get; set; } = CreateOrder(1, "Default", DateTime.UnixEpoch, 0, "Pending");
        public int? CreatedOrderId { get; set; }
        public bool UpdateResult { get; set; }
        public Order? UpdatedOrder { get; private set; }
        public int? LastFoundId { get; private set; }
        public int FindCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public string? LastCartOwnerId { get; private set; }
        public string? LastCustomerName { get; private set; }
        public string? LastCustomerEmail { get; private set; }
        public string? LastShippingAddress { get; private set; }
        public string? LastPaymentMethod { get; private set; }

        public Task<IQueryable<Order>> AllAsNoTracking() => Task.FromResult(Orders.AsQueryable());

        public Task AddAsync(Order entity) => Task.CompletedTask;

        public Task<Order> FindByIdAsync(int id) => Task.FromResult(OrderDetails);

        public Task DeleteAsync(int id) => Task.CompletedTask;

        public Task<Order> FindOrderWithProductsByIdAsync(int id)
        {
            LastFoundId = id;
            FindCalls++;
            return Task.FromResult(OrderDetails);
        }

        public Task<int?> CreateFromCartAsync(string cartOwnerId, string customerName, string customerEmail, string addressForShipping, string paymentMethod)
        {
            LastCartOwnerId = cartOwnerId;
            LastCustomerName = customerName;
            LastCustomerEmail = customerEmail;
            LastShippingAddress = addressForShipping;
            LastPaymentMethod = paymentMethod;
            return Task.FromResult(CreatedOrderId);
        }

        public Task<bool> UpdateOrderAsync(Order newOrderData)
        {
            UpdatedOrder = newOrderData;
            UpdateCalls++;
            return Task.FromResult(UpdateResult);
        }
    }
}

[TestFixture]
public sealed class CategoryServiceTests
{
    private RecordingCategoryRepository _repository = null!;
    private CategoryService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new RecordingCategoryRepository();
        _service = new CategoryService(_repository, TestMapper.Create());
    }

    [Test]
    public async Task GetAllCategoriesAsync_ConsumesAsyncSequenceAndMapsEveryCategory()
    {
        _repository.Categories =
        [
            CreateCategory(1, "Books"),
            CreateCategory(2, "Games")
        ];

        var categories = (await _service.GetAllCategoriesAsync()).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(categories, Has.Count.EqualTo(2));
            Assert.That(categories.Select(category => category.CategoryName), Is.EqualTo(new[] { "Books", "Games" }));
            Assert.That(_repository.EnumerationCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void FindByName_EmptyName_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.FindByName("  "));
        Assert.That(_repository.LastSearchedName, Is.Null);
    }

    [Test]
    public async Task FindByName_ValidName_ForwardsNameAndMapsCategory()
    {
        _repository.Category = CreateCategory(4, "Garden");

        var result = await _service.FindByName("Garden");

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastSearchedName, Is.EqualTo("Garden"));
            Assert.That(result.CategoryId, Is.EqualTo(4));
            Assert.That(result.CategoryName, Is.EqualTo("Garden"));
        });
    }

    private static Category CreateCategory(int id, string name) => new()
    {
        CategoryId = id,
        CategoryName = name,
        CategoryDescription = $"{name} description",
        Icon = "bi-grid",
        Color = "#123456"
    };

    private sealed class RecordingCategoryRepository : ICategoryRepository
    {
        public IReadOnlyList<Category> Categories { get; set; } = [];
        public Category Category { get; set; } = CreateCategory(1, "Default");
        public int EnumerationCount { get; private set; }
        public string? LastSearchedName { get; private set; }

        public Task<IAsyncEnumerable<Category>> GetAllCategoriesAsync()
        {
            return Task.FromResult(EnumerateCategories());
        }

        public Task<Category> FindByName(string name)
        {
            LastSearchedName = name;
            return Task.FromResult(Category);
        }

        private async IAsyncEnumerable<Category> EnumerateCategories()
        {
            EnumerationCount++;
            foreach (var category in Categories)
            {
                await Task.Yield();
                yield return category;
            }
        }
    }
}
