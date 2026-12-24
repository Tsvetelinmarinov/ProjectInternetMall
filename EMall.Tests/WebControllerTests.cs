using System.Security.Claims;
using AutoMapper;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Controllers;
using EMall.ViewComponents.CartCounter;
using EMall.Data.EntityModels;
using EMall.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace EMall.Tests;

[TestFixture]
public sealed class CartControllerTests
{
    private StubCartService _cart = null!;
    private StubOrderService _orders = null!;
    private CartController _controller = null!;
    private const string OwnerId = "test-owner";

    [SetUp]
    public void SetUp()
    {
        _cart = new StubCartService();
        _orders = new StubOrderService();
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.Email, "customer@example.test")],
                "test"))
        };
        _controller = new CartController(_cart, _orders, new StubOwnerMetadata(), TestMapper.Create())
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, new TestTempDataProvider())
        };
    }

    [TearDown]
    public void TearDown() => _controller?.Dispose();

    [Test]
    public async Task Index_LoadsCartForOwner()
    {
        _cart.Items = [CartItem(5, 2, 10)];

        var result = await _controller.Index();

        Assert.Multiple(() =>
        {
            Assert.That(_cart.LastOwnerId, Is.EqualTo(OwnerId));
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(((List<CartItemViewModel>)((ViewResult)result).Model!).Single().Product?.Price, Is.EqualTo(10));
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task AddAsync_InvalidProduct_ReturnsBadRequestWithoutServiceCall(int id)
    {
        var result = await _controller.AddAsync(id);

        Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        Assert.That(_cart.AddCalls, Is.Zero);
    }

    [Test]
    public async Task AddAsync_ValidProduct_AddsOneAndReturnsSuccess()
    {
        var result = await _controller.AddAsync(12);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Assert.That(_cart.AddCalls, Is.EqualTo(1));
            Assert.That(_cart.LastProductId, Is.EqualTo(12));
            Assert.That(_cart.LastQuantity, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task AddAsync_InsufficientStock_ReturnsConflictWithMessage()
    {
        _cart.AddResult = false;

        var result = await _controller.AddAsync(12);

        Assert.That(result, Is.TypeOf<ConflictObjectResult>());
        Assert.That(ReadProperty(((ConflictObjectResult)result).Value!, "message"),
            Is.EqualTo("Няма достатъчно налични бройки от този продукт."));
    }

    [Test]
    public async Task UpdateQuantity_InvalidIdOrQuantity_ReturnsBadRequest()
    {
        var invalidIdResult = await _controller.UpdateQuantity(0, 1);
        var invalidQuantityResult = await _controller.UpdateQuantity(1, 101);

        Assert.Multiple(() =>
        {
            Assert.That(invalidIdResult, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(invalidQuantityResult, Is.TypeOf<BadRequestObjectResult>());
            Assert.That(_cart.UpdateCalls, Is.Zero);
        });
    }

    [Test]
    public async Task UpdateQuantity_NonAjaxRequest_RedirectsToCart()
    {
        var result = await _controller.UpdateQuantity(5, 3);

        Assert.That(result, Is.TypeOf<RedirectToActionResult>());
        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Index"));
    }

    [Test]
    public async Task UpdateQuantity_AjaxStockLimit_ReturnsConflict()
    {
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";
        _cart.UpdateResult = false;

        var result = await _controller.UpdateQuantity(5, 4);

        Assert.That(result, Is.TypeOf<ConflictObjectResult>());
    }

    [Test]
    public async Task UpdateQuantity_AjaxMissingProduct_ReturnsNotFound()
    {
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";
        _cart.Items = [];

        var result = await _controller.UpdateQuantity(5, 3);

        Assert.That(result, Is.TypeOf<NotFoundObjectResult>());
    }

    [Test]
    public async Task UpdateQuantity_AjaxRequest_ReturnsLineAndCartTotals()
    {
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";
        _cart.Items = [CartItem(5, 3, 10), CartItem(8, 2, 4)];

        var result = await _controller.UpdateQuantity(5, 3);
        var response = ((OkObjectResult)result).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<OkObjectResult>());
            Assert.That(ReadProperty(response, "quantity"), Is.EqualTo(3));
            Assert.That(ReadProperty(response, "lineTotal"), Is.EqualTo((30d).ToString("C")));
            Assert.That(ReadProperty(response, "cartTotal"), Is.EqualTo((38d).ToString("C")));
        });
    }

    [Test]
    public async Task Remove_InvalidId_ReturnsBadRequest()
    {
        var result = await _controller.Remove(0);

        Assert.That(result, Is.TypeOf<BadRequestObjectResult>());
        Assert.That(_cart.RemoveCalls, Is.Zero);
    }

    [Test]
    public async Task Remove_NonAjaxRequest_RedirectsToCart()
    {
        var result = await _controller.Remove(6);

        Assert.That(result, Is.TypeOf<RedirectToActionResult>());
        Assert.That(_cart.LastProductId, Is.EqualTo(6));
    }

    [Test]
    public async Task Remove_AjaxRequest_ReturnsRemainingCountAndTotal()
    {
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";
        _cart.Items = [CartItem(8, 2, 4)];

        var result = await _controller.Remove(6);
        var response = ((OkObjectResult)result).Value!;

        Assert.Multiple(() =>
        {
            Assert.That(ReadProperty(response, "itemCount"), Is.EqualTo(1));
            Assert.That(ReadProperty(response, "cartTotal"), Is.EqualTo((8d).ToString("C")));
        });
    }

    [Test]
    public async Task Checkout_EmptyCart_RedirectsToIndex()
    {
        _cart.Items = [];

        var result = await _controller.Checkout();

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Index"));
    }

    [Test]
    public async Task Checkout_InsufficientStock_RedirectsToCartWithMessage()
    {
        var item = CartItem(2, 2, 9);
        item.Product!.StockQuantity = 1;
        _cart.Items = [item];

        var result = await _controller.Checkout();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Index"));
            Assert.That(_controller.TempData["CheckoutError"], Does.Contain("надвишава текущата наличност"));
        });
    }

    [Test]
    public async Task Checkout_NonEmptyCart_ReturnsCheckoutModel()
    {
        _cart.Items = [CartItem(2, 1, 9)];

        var result = await _controller.Checkout();
        var model = (CheckoutViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(model.CartItems, Has.Count.EqualTo(1));
            Assert.That(model.CustomerEmail, Is.EqualTo("customer@example.test"));
        });
    }

    [TestCase(nameof(CartController.Checkout))]
    [TestCase(nameof(CartController.SelectPaymentMethod))]
    public void CheckoutEndpoints_RequireAuthentication(string actionName)
    {
        var action = typeof(CartController).GetMethod(actionName);

        Assert.That(action, Is.Not.Null);
        Assert.That(action!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: false), Is.Not.Empty);
    }

    [Test]
    public async Task SelectPaymentMethod_InvalidPayment_ReturnsCheckoutWithErrorsAndCart()
    {
        _cart.Items = [CartItem(2, 1, 9)];

        var result = await _controller.SelectPaymentMethod(Checkout("cash-on-delivery"));

        Assert.Multiple(() =>
        {
            Assert.That(((ViewResult)result).ViewName, Is.EqualTo("Checkout"));
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(((CheckoutViewModel)((ViewResult)result).Model!).CartItems, Has.Count.EqualTo(1));
            Assert.That(_orders.CreateCalls, Is.Zero);
        });
    }

    [Test]
    public async Task SelectPaymentMethod_InvalidPaymentWithEmptyCart_RedirectsToIndex()
    {
        _cart.Items = [];

        var result = await _controller.SelectPaymentMethod(Checkout("invalid"));

        Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Index"));
    }

    [Test]
    public async Task SelectPaymentMethod_NullOrderId_SetsErrorAndRedirectsToCart()
    {
        _orders.CreatedOrderId = null;

        var result = await _controller.SelectPaymentMethod(Checkout("cash"));

        Assert.Multiple(() =>
        {
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Index"));
            Assert.That(_controller.TempData.ContainsKey("CheckoutError"), Is.True);
            Assert.That(_orders.LastPaymentMethod, Is.EqualTo("cash"));
        });
    }

    [Test]
    public async Task SelectPaymentMethod_UsesProfileEmailInsteadOfSubmittedEmail()
    {
        var checkout = Checkout("cash");
        checkout.CustomerEmail = "someone-else@example.test";

        await _controller.SelectPaymentMethod(checkout);

        Assert.That(_orders.LastEmail, Is.EqualTo("customer@example.test"));
    }

    [TestCase(" CASH ", "cash")]
    [TestCase("bank-transfer", "bank-transfer")]
    [TestCase("ePay", "epay")]
    [TestCase("PayPal", "paypal")]
    public async Task SelectPaymentMethod_ValidPayment_CreatesOrderAndRedirectsToConfirmation(string submittedMethod, string expectedMethod)
    {
        _orders.CreatedOrderId = 71;

        var result = await _controller.SelectPaymentMethod(Checkout(submittedMethod));

        var redirect = (RedirectToActionResult)result;
        Assert.Multiple(() =>
        {
            Assert.That(redirect.ActionName, Is.EqualTo("OrderConfirmation"));
            Assert.That(redirect.RouteValues!["orderId"], Is.EqualTo(71));
            Assert.That(_orders.LastCartOwnerId, Is.EqualTo(OwnerId));
            Assert.That(_orders.LastPaymentMethod, Is.EqualTo(expectedMethod));
            Assert.That(_orders.LastEmail, Is.EqualTo("customer@example.test"));
            Assert.That(_orders.LastAddress, Is.EqualTo("123 Test Street"));
            Assert.That(_controller.TempData.ContainsKey("OrderConfirmationMessage"), Is.True);
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void OrderConfirmation_InvalidId_ReturnsNotFound(int orderId)
    {
        Assert.That(_controller.OrderConfirmation(orderId), Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public void OrderConfirmation_ValidId_ReturnsViewAndFallbackMessage()
    {
        var result = _controller.OrderConfirmation(31);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(_controller.ViewBag.OrderId, Is.EqualTo(31));
            Assert.That(_controller.ViewBag.ConfirmationMessage, Is.EqualTo("Поръчката е записана."));
        });
    }

    private static CheckoutViewModel Checkout(string paymentMethod) => new()
    {
        CustomerName = "Customer Name",
        CustomerEmail = "customer@example.test",
        AddressForShipping = "123 Test Street",
        PaymentMethod = paymentMethod
    };

    private static CartItemServiceModel CartItem(int productId, int quantity, double price) => new()
    {
        Id = productId,
        OwnerId = OwnerId,
        ProductId = productId,
        Quantity = quantity,
        Product = new Product { ProductId = productId, ProductName = $"Product {productId}", Price = price, StockQuantity = 10 }
    };

    private static object? ReadProperty(object source, string name) => source.GetType().GetProperty(name)!.GetValue(source);

    private sealed class StubCartService : ICartService
    {
        public IEnumerable<CartItemServiceModel> Items { get; set; } = [];
        public string? LastOwnerId { get; private set; }
        public int LastProductId { get; private set; }
        public int LastQuantity { get; private set; }
        public int AddCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public int RemoveCalls { get; private set; }
        public bool AddResult { get; set; } = true;
        public bool UpdateResult { get; set; } = true;

        public Task<IEnumerable<CartItemServiceModel>> GetAllAsync(string ownerId)
        {
            LastOwnerId = ownerId;
            return Task.FromResult(Items);
        }

        public Task<bool> AddAsync(string ownerId, int productId, int quantity)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            LastQuantity = quantity;
            AddCalls++;
            return Task.FromResult(AddResult);
        }

        public Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            LastQuantity = quantity;
            UpdateCalls++;
            return Task.FromResult(UpdateResult);
        }

        public Task RemoveAsync(string ownerId, int productId)
        {
            LastOwnerId = ownerId;
            LastProductId = productId;
            RemoveCalls++;
            return Task.CompletedTask;
        }

        public Task ClearAsync(string ownerId) => Task.CompletedTask;
        public Task MergeAsync(string guestId, string loggedInUserId) => Task.CompletedTask;
    }

    private sealed class StubOrderService : IOrderService
    {
        public int? CreatedOrderId { get; set; } = 11;
        public int CreateCalls { get; private set; }
        public string? LastCartOwnerId { get; private set; }
        public string? LastPaymentMethod { get; private set; }
        public string? LastEmail { get; private set; }
        public string? LastAddress { get; private set; }

        public Task<int?> CreateFromCart(string cartOwnerId, string customerName, string customerEmail, string addressForShipping, string paymentMethod)
        {
            LastCartOwnerId = cartOwnerId;
            LastEmail = customerEmail;
            LastAddress = addressForShipping;
            LastPaymentMethod = paymentMethod;
            CreateCalls++;
            return Task.FromResult(CreatedOrderId);
        }

        public Task<IEnumerable<OrderServiceModel>> GetAllOrders(string? sortBy, string? sortDir) => Task.FromResult<IEnumerable<OrderServiceModel>>([]);
        public Task<OrderServiceModel> FindOrderById(int? id) => throw new NotImplementedException();
        public Task<bool> UpdateOrder(OrderServiceModel inputServiceModel) => Task.FromResult(false);
    }

    private sealed class StubOwnerMetadata : ICartOwnerMetadata
    {
        public Task<string> GetOwnerId() => Task.FromResult(OwnerId);
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}

[TestFixture]
public sealed class CatalogAndHomeControllerTests
{
    [Test]
    public async Task CatalogIndex_MapsCategoriesToViewModels()
    {
        var service = new StubCategoryService
        {
            Categories =
            [
                new CategoryServiceModel
                {
                    CategoryId = 3,
                    CategoryName = "Books",
                    CategoryDescription = "Printed books",
                    Icon = "bi-book",
                    Color = "#123456"
                }
            ]
        };
        var controller = new CatalogController(service, TestMapper.Create());

        var result = await controller.Index();

        Assert.That(((CategoryViewModel)((IEnumerable<CategoryViewModel>)((ViewResult)result).Model!).Single()).CategoryName, Is.EqualTo("Books"));
        controller.Dispose();
    }

    [Test]
    public void HomeEndpoints_ReturnTheirViews()
    {
        var controller = new HomeController();

        Assert.Multiple(() =>
        {
            Assert.That(controller.Index(), Is.TypeOf<ViewResult>());
            Assert.That(controller.Error(), Is.TypeOf<ViewResult>());
        });
        controller.Dispose();
    }

    [Test]
    public async Task CartCounter_UsesAuthenticatedUserId()
    {
        var service = new StubCartCounterService { Items = [new CartItemServiceModel { OwnerId = "user-4", ProductId = 1, Quantity = 1 }] };
        var component = new CartCounterViewComponent(service)
        {
            ViewComponentContext = new Microsoft.AspNetCore.Mvc.ViewComponents.ViewComponentContext
            {
                ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(new ClaimsIdentity(
                            [new Claim(ClaimTypes.NameIdentifier, "user-4")], "test"))
                    }
                }
            }
        };

        var result = await component.InvokeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewViewComponentResult>());
            Assert.That(((ViewViewComponentResult)result).ViewData!.Model, Is.EqualTo(1));
            Assert.That(service.LastOwnerId, Is.EqualTo("user-4"));
        });
    }

    [Test]
    public async Task CartCounter_InvalidOrMissingGuestCookie_ReturnsZeroWithoutServiceCall()
    {
        var service = new StubCartCounterService();
        var component = new CartCounterViewComponent(service)
        {
            ViewComponentContext = new Microsoft.AspNetCore.Mvc.ViewComponents.ViewComponentContext
            {
                ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { HttpContext = new DefaultHttpContext() }
            }
        };

        var result = await component.InvokeAsync();

        Assert.That(((ViewViewComponentResult)result).ViewData!.Model, Is.EqualTo(0));
        Assert.That(service.GetCalls, Is.Zero);
    }

    [Test]
    public async Task CartCounter_ValidGuestCookie_UsesGuestIdAndCountsItems()
    {
        var guestId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"CartCookie={guestId}";
        var service = new StubCartCounterService
        {
            Items =
            [
                new CartItemServiceModel { OwnerId = guestId, ProductId = 1, Quantity = 1 },
                new CartItemServiceModel { OwnerId = guestId, ProductId = 2, Quantity = 5 }
            ]
        };
        var component = new CartCounterViewComponent(service)
        {
            ViewComponentContext = new Microsoft.AspNetCore.Mvc.ViewComponents.ViewComponentContext
            {
                ViewContext = new Microsoft.AspNetCore.Mvc.Rendering.ViewContext { HttpContext = context }
            }
        };

        var result = await component.InvokeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(((ViewViewComponentResult)result).ViewData!.Model, Is.EqualTo(2));
            Assert.That(service.LastOwnerId, Is.EqualTo(guestId));
        });
    }

    private sealed class StubCategoryService : ICategoryService
    {
        public IEnumerable<CategoryServiceModel> Categories { get; init; } = [];
        public Task<IEnumerable<CategoryServiceModel>> GetAllCategoriesAsync() => Task.FromResult(Categories);
        public Task<CategoryServiceModel> FindByName(string name) => throw new NotImplementedException();
    }

    private sealed class StubCartCounterService : ICartService
    {
        public IEnumerable<CartItemServiceModel> Items { get; init; } = [];
        public string? LastOwnerId { get; private set; }
        public int GetCalls { get; private set; }

        public Task<IEnumerable<CartItemServiceModel>> GetAllAsync(string ownerId)
        {
            LastOwnerId = ownerId;
            GetCalls++;
            return Task.FromResult(Items);
        }

        public Task<bool> AddAsync(string ownerId, int productId, int quantity) => Task.FromResult(true);
        public Task RemoveAsync(string ownerId, int productId) => Task.CompletedTask;
        public Task<bool> UpdateQuantityAsync(string ownerId, int productId, int quantity) => Task.FromResult(true);
        public Task ClearAsync(string ownerId) => Task.CompletedTask;
        public Task MergeAsync(string guestId, string loggedInUserId) => Task.CompletedTask;
    }
}
