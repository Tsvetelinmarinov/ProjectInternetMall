using EMall.Areas.Administration.Controllers;
using EMall.Areas.Administration.ViewModels.Order;
using EMall.Areas.Administration.ViewModels.Order.Common;
using EMall.Areas.Administration.ViewModels.OrderProduct;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EMall.Tests;

[TestFixture]
public sealed class AdminOrdersControllerTests
{
    private StubOrderService _service = null!;
    private OrdersController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new StubOrderService();
        var context = new DefaultHttpContext();
        _controller = new OrdersController(_service)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, new TestTempDataProvider())
        };
    }

    [TearDown]
    public void TearDown() => _controller?.Dispose();

    [Test]
    public async Task Index_DefaultsSortingAndBuildsOrderModels()
    {
        _service.Orders = [CreateOrder(4, "Processing"), CreateOrder(2, "Pending")];

        var result = await _controller.Index(null, null);
        var models = (List<OrderViewModel>)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(_service.LastSortBy, Is.EqualTo("date"));
            Assert.That(_service.LastSortDirection, Is.EqualTo("asc"));
            Assert.That(models.Select(order => order.OrderId), Is.EqualTo(new[] { 4, 2 }));
            Assert.That(models[0].Status, Is.EqualTo(OrderStatus.Processing));
            Assert.That(_controller.ViewBag.TotalOrders, Is.EqualTo(2));
            Assert.That(_controller.ViewBag.TotalPages, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Index_ClampsPageAndShowsTheExpectedSlice()
    {
        _service.Orders = Enumerable.Range(1, 12).Select(id => CreateOrder(id, "Pending")).ToList();

        var result = await _controller.Index("number", "desc", 99);
        var models = (List<OrderViewModel>)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(_service.LastSortBy, Is.EqualTo("number"));
            Assert.That(_service.LastSortDirection, Is.EqualTo("desc"));
            Assert.That(_controller.ViewBag.PageNumber, Is.EqualTo(2));
            Assert.That(_controller.ViewBag.TotalPages, Is.EqualTo(2));
            Assert.That(models, Has.Count.EqualTo(2));
            Assert.That(models.Select(order => order.OrderId), Is.EqualTo(new[] { 11, 12 }));
        });
    }

    [Test]
    public async Task OrderDetails_MapsOrderAndProductDetails()
    {
        var order = CreateOrder(15, "Processing");
        order.Products = [CreateOrderProduct(15, 7)];
        _service.OrderDetails = order;

        var result = await _controller.OrderDetails(15);
        var model = (OrderViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(_service.LastFindId, Is.EqualTo(15));
            Assert.That(model.OrderId, Is.EqualTo(15));
            Assert.That(model.Products!.Single().Product?.ProductName, Is.EqualTo("Test product"));
            Assert.That(model.Products.Single().Product?.Category.CategoryName, Is.EqualTo("Test category"));
            Assert.That(model.Products.Single().Product?.Claims.Single().ClaimValue, Is.EqualTo("Black"));
        });
    }

    [Test]
    public async Task EditOrderGet_MapsOrderForEditing()
    {
        _service.OrderDetails = CreateOrder(9, "Shipped");

        var result = await _controller.EditOrder(9);
        var model = (OrderViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(model.OrderId, Is.EqualTo(9));
            Assert.That(model.Status, Is.EqualTo(OrderStatus.Shipped));
            Assert.That(model.PaymentMethod, Is.EqualTo("paypal"));
        });
    }

    [Test]
    public async Task EditOrderPost_MapsIncomingValuesAndUsesPersistedPaymentAndProducts()
    {
        var persistedOrder = CreateOrder(6, "Processing");
        persistedOrder.Products = [CreateOrderProduct(6, 8)];
        _service.OrderDetails = persistedOrder;
        _service.UpdateResult = true;
        var submitted = new OrderViewModel
        {
            OrderId = 6,
            CustomerName = "New Customer",
            CustomerEmail = "new@example.test",
            AddressForShipping = "New address",
            Status = OrderStatus.Shipped,
            CreatedOn = new DateTime(2026, 9, 1),
            PaymentMethod = "cash",
            TotalPrice = 42
        };

        var result = await _controller.EditOrder(6, submitted);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(_service.UpdatedOrder!.CustomerName, Is.EqualTo("New Customer"));
            Assert.That(_service.UpdatedOrder.CustomerEmail, Is.EqualTo("new@example.test"));
            Assert.That(_service.UpdatedOrder.PaymentMethod, Is.EqualTo("paypal"));
            Assert.That(_service.UpdatedOrder.Products!.Single().ProductId, Is.EqualTo(8));
            Assert.That(_service.UpdatedOrder.Products.Single().Product?.Category?.CategoryName, Is.EqualTo("Test category"));
            Assert.That(_service.UpdatedOrder.Status, Is.EqualTo("Shipped"));
            Assert.That(_controller.TempData.ContainsKey("UpdateOprOk"), Is.True);
        });
    }

    [Test]
    public async Task EditOrderPost_FailedUpdateSetsFailureNotification()
    {
        _service.OrderDetails = CreateOrder(3, "Pending");
        _service.OrderDetails.Products = [];
        _service.UpdateResult = false;
        var submitted = new OrderViewModel
        {
            OrderId = 3,
            CustomerName = "Customer",
            CustomerEmail = "customer@example.test",
            AddressForShipping = "Shipping address",
            Status = OrderStatus.Pending,
            TotalPrice = 1
        };

        await _controller.EditOrder(3, submitted);

        Assert.That(_controller.TempData.ContainsKey("UpdateOprFailed"), Is.True);
    }

    private static OrderServiceModel CreateOrder(int id, string status) => new()
    {
        OrderId = id,
        CustomerName = $"Customer {id}",
        CustomerEmail = $"customer{id}@example.test",
        AddressForShipping = "1 Test Street",
        PaymentMethod = "paypal",
        Status = status,
        CreatedOn = new DateTime(2026, 1, id),
        TotalPrice = id * 10m
    };

    private static OrderProductServiceModel CreateOrderProduct(int orderId, int productId) => new()
    {
        OrderId = orderId,
        ProductId = productId,
        Quantity = 2,
        Product = new ProductServiceModel
        {
            ProductId = productId,
            ProductName = "Test product",
            Description = "Product description",
            Price = 21,
            Claims = [new ProductClaimServiceModel { ClaimName = "Color", ClaimValue = "Black" }],
            Category = new CategoryServiceModel
            {
                CategoryId = 1,
                CategoryName = "Test category",
                CategoryDescription = "Category description",
                Icon = "bi-box",
                Color = "#123456"
            }
        }
    };

    private sealed class StubOrderService : IOrderService
    {
        public IEnumerable<OrderServiceModel> Orders { get; set; } = [];
        public OrderServiceModel OrderDetails { get; set; } = CreateOrder(1, "Pending");
        public OrderServiceModel? UpdatedOrder { get; private set; }
        public bool UpdateResult { get; set; }
        public string? LastSortBy { get; private set; }
        public string? LastSortDirection { get; private set; }
        public int? LastFindId { get; private set; }

        public Task<IEnumerable<OrderServiceModel>> GetAllOrders(string? sortBy, string? sortDir)
        {
            LastSortBy = sortBy;
            LastSortDirection = sortDir;
            return Task.FromResult(Orders);
        }

        public Task<OrderServiceModel> FindOrderById(int? id)
        {
            LastFindId = id;
            return Task.FromResult(OrderDetails);
        }

        public Task<bool> UpdateOrder(OrderServiceModel inputServiceModel)
        {
            UpdatedOrder = inputServiceModel;
            return Task.FromResult(UpdateResult);
        }

        public Task<int?> CreateFromCart(string cartOwnerId, string customerName, string customerEmail, string addressForShipping, string paymentMethod) => Task.FromResult<int?>(null);
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
