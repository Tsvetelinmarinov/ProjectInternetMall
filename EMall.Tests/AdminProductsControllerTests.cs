using EMall.Areas.Administration.Controllers;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Exceptions;
using EMall.ViewModels;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;

namespace EMall.Tests;

[TestFixture]
public sealed class AdminProductsControllerTests
{
    private StubCategoryService _categories = null!;
    private StubProductService _products = null!;
    private ProductsController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _categories = new StubCategoryService { Categories = [CreateCategory()] };
        _products = new StubProductService();
        var context = new DefaultHttpContext();
        _controller = new ProductsController(
            _categories,
            _products,
            TestMapper.Create(),
            new TestWebHostEnvironment(),
            NullLogger<ProductsController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context },
            TempData = new TempDataDictionary(context, new TestTempDataProvider())
        };
    }

    [TearDown]
    public void TearDown() => _controller?.Dispose();

    [Test]
    public async Task Index_ReturnsMappedCategories()
    {
        var result = await _controller.Index();

        var categories = (IEnumerable<CategoryViewModel>)((ViewResult)result).Model!;
        Assert.That(categories.Single().CategoryName, Is.EqualTo("Office"));
    }

    [Test]
    public async Task AddProductGet_PopulatesCategoryOptions()
    {
        var result = await _controller.AddProduct();

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(((IEnumerable<SelectListItem>)_controller.ViewBag.Categories).Single().Value, Is.EqualTo("Office"));
        });
    }

    [Test]
    public async Task AddProductPost_InvalidModel_ReturnsViewAndCategories()
    {
        _controller.ModelState.AddModelError("ProductName", "Required");

        var result = await _controller.AddProduct(CreateProduct(), null);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(_controller.ViewBag.Categories, Is.Not.Null);
            Assert.That(_products.AddCalls, Is.Zero);
        });
    }

    [Test]
    public async Task AddProductPost_WrongNumberOfImages_ReturnsValidationError()
    {
        var result = await _controller.AddProduct(CreateProduct(), [CreateFile("one.jpg", "image/jpeg")]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(_products.AddCalls, Is.Zero);
        });
    }

    [Test]
    public async Task ShowProducts_UnknownCategory_ReturnsNotFound()
    {
        var result = await _controller.ShowProducts(404);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public async Task ShowProducts_FiltersSortsAndPaginatesProducts()
    {
        _categories.Categories = [CreateCategory(Enumerable.Range(1, 23)
            .Select(id => CreateProduct(id, $"Device {id:00}", id)).ToList())];

        var result = await _controller.ShowProducts(1, "price", "desc", " Device ", page: 2);
        var products = (List<ProductViewModel>)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(products, Has.Count.EqualTo(3));
            Assert.That(products.Select(product => product.ProductId), Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(_controller.ViewBag.TotalPages, Is.EqualTo(2));
            Assert.That(_controller.ViewBag.CurrentPage, Is.EqualTo(2));
            Assert.That(_controller.ViewBag.SearchTerm, Is.EqualTo("Device"));
        });
    }

    [Test]
    public async Task ShowProducts_Ajax_ReturnsPartialView()
    {
        _categories.Categories = [CreateCategory([CreateProduct(1, "Laptop", 50)])];
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";

        var result = await _controller.ShowProducts(1);

        Assert.That(((PartialViewResult)result).ViewName, Is.EqualTo("_ProductResults"));
    }

    [TestCase(null)]
    [TestCase(0)]
    [TestCase(-1)]
    public async Task DetailsGet_InvalidId_ReturnsNotFound(int? id)
    {
        var result = await _controller.Details(id);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public async Task DetailsGet_UnknownProduct_ReturnsNotFound()
    {
        var result = await _controller.Details(404);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public async Task DetailsGet_ExistingProductMapsCategoryAndClaims()
    {
        _categories.Categories = [CreateCategory([CreateProduct(5, "Desk", 25)])];

        var result = await _controller.Details(5);
        var model = (ProductViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(model.ProductName, Is.EqualTo("Desk"));
            Assert.That(model.StockQuantity, Is.EqualTo(6));
            Assert.That(model.Category.CategoryName, Is.EqualTo("Office"));
            Assert.That(model.ImageUrls, Is.EqualTo(new[] { "/desk.jpg" }));
            Assert.That(((IEnumerable<SelectListItem>)_controller.ViewBag.Categories).Single().Text, Is.EqualTo("Office"));
        });
    }

    [Test]
    public async Task DetailsPost_InvalidId_ReturnsNotFound()
    {
        var result = await _controller.Details(0, CreateProduct(), null);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public async Task DetailsPost_ProductMissing_ReturnsNotFound()
    {
        var result = await _controller.Details(52, CreateProduct(), null);

        Assert.That(result, Is.TypeOf<NotFoundResult>());
    }

    [Test]
    public async Task DetailsPost_InvalidCategory_ReturnsViewAndPreservesSavedImages()
    {
        _categories.Categories = [CreateCategory([CreateProduct(5, "Desk", 25)])];
        var submitted = CreateProduct();
        submitted.Category.CategoryName = "Not a category";

        var result = await _controller.Details(5, submitted, null);
        var model = (ProductViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(model.ImageUrls, Is.EqualTo(new[] { "/desk.jpg" }));
            Assert.That(model.Category.CategoryName, Is.EqualTo("Office"));
            Assert.That(_products.UpdateCalls, Is.Zero);
        });
    }

    [Test]
    public async Task DetailsPost_IncompleteImageReplacement_ReturnsValidationError()
    {
        _categories.Categories = [CreateCategory([CreateProduct(5, "Desk", 25)])];

        var result = await _controller.Details(5, CreateProduct(), [CreateFile("new.jpg", "image/jpeg")]);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(_controller.ModelState.IsValid, Is.False);
            Assert.That(_products.UpdateCalls, Is.Zero);
        });
    }

    [Test]
    public async Task DetailsPost_ValidWithoutNewImages_UpdatesAndKeepsExistingImages()
    {
        _categories.Categories = [CreateCategory([CreateProduct(5, "Desk", 25)])];

        var result = await _controller.Details(5, CreateProduct(), null);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.TypeOf<RedirectToActionResult>());
            Assert.That(((RedirectToActionResult)result).ActionName, Is.EqualTo("Details"));
            Assert.That(_products.UpdateCalls, Is.EqualTo(1));
            Assert.That(_products.LastReplaceImages, Is.False);
            Assert.That(_products.LastUpdatedProduct!.ImageUrls, Is.EqualTo(new[] { "/desk.jpg" }));
            Assert.That(_products.LastUpdatedProduct.StockQuantity, Is.EqualTo(11));
            Assert.That(_controller.TempData.ContainsKey("ProductUpdateSuccess"), Is.True);
        });
    }

    [Test]
    public async Task Delete_DeletesProductAndRedirectsToItsCategory()
    {
        _products.ImagesToDelete = [];

        var result = await _controller.Delete(5, 2);

        var redirect = (RedirectToActionResult)result;
        Assert.Multiple(() =>
        {
            Assert.That(_products.LastDeletedProductId, Is.EqualTo(5));
            Assert.That(redirect.ActionName, Is.EqualTo("ShowProducts"));
            Assert.That(redirect.RouteValues!["categoryId"], Is.EqualTo(2));
            Assert.That(_controller.TempData.ContainsKey("SuccessDeleting"), Is.True);
        });
    }

    private static CategoryServiceModel CreateCategory(IEnumerable<ProductServiceModel>? products = null) => new()
    {
        CategoryId = 1,
        CategoryName = "Office",
        CategoryDescription = "Office goods",
        Icon = "bi-briefcase",
        Color = "#123456",
        Products = products
    };

    private static ProductServiceModel CreateProduct(int id = 5, string name = "Desk", double price = 25) => new()
    {
        ProductId = id,
        ProductName = name,
        Description = "Office desk",
        Price = price,
        StockQuantity = 6,
        ImageUrls = ["/desk.jpg"],
        Claims = [new ProductClaimServiceModel { ClaimName = "Material", ClaimValue = "Wood" }],
        Category = new CategoryServiceModel
        {
            CategoryId = 1,
            CategoryName = "Office",
            CategoryDescription = "Office goods",
            Icon = "bi-briefcase",
            Color = "#123456"
        }
    };

    private static ProductViewModel CreateProduct() => new()
    {
        ProductId = 5,
        ProductName = "Updated desk",
        Description = "Updated description",
        Price = 30,
        StockQuantity = 11,
        ImageUrls = ["/desk.jpg"],
        Claims = [new ProductClaimViewModel { ClaimName = "Material", ClaimValue = "Metal" }],
        Category = new CategoryViewModel { CategoryId = 1, CategoryName = "Office" }
    };

    private static IFormFile CreateFile(string fileName, string contentType)
    {
        var stream = new MemoryStream([1, 2, 3]);
        return new FormFile(stream, 0, stream.Length, "imageFiles", fileName) { Headers = new HeaderDictionary(), ContentType = contentType };
    }

    private sealed class StubCategoryService : ICategoryService
    {
        public IEnumerable<CategoryServiceModel> Categories { get; set; } = [CreateCategory()];
        public Task<IEnumerable<CategoryServiceModel>> GetAllCategoriesAsync() => Task.FromResult(Categories);
        public Task<CategoryServiceModel> FindByName(string name) => Task.FromResult(Categories.Single(category => category.CategoryName == name));
    }

    private sealed class StubProductService : IProductService
    {
        public int AddCalls { get; private set; }
        public int UpdateCalls { get; private set; }
        public bool LastReplaceImages { get; private set; }
        public ProductServiceModel? LastUpdatedProduct { get; private set; }
        public int? LastDeletedProductId { get; private set; }
        public IEnumerable<string> ImagesToDelete { get; set; } = [];

        public Task<IEnumerable<ProductServiceModel>> GetAllProductsForCategory(int categoryId) => Task.FromResult<IEnumerable<ProductServiceModel>>([]);
        public Task<bool> AddAsync(ProductServiceModel? productServiceModel)
        {
            AddCalls++;
            return Task.FromResult(true);
        }
        public Task<IEnumerable<string>> UpdateAsync(ProductServiceModel productServiceModel, bool replaceImages)
        {
            UpdateCalls++;
            LastReplaceImages = replaceImages;
            LastUpdatedProduct = productServiceModel;
            return Task.FromResult<IEnumerable<string>>([]);
        }
        public Task DeleteAsync(int id) => Task.CompletedTask;
        public Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id)
        {
            LastDeletedProductId = id;
            return Task.FromResult(ImagesToDelete);
        }
        public Task<ProductServiceModel> FindByIdAsync(int id) => throw new NotImplementedException();
    }

    private sealed class TestWebHostEnvironment : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "EMall.Tests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = Path.GetTempPath();
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = Path.GetTempPath();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();
        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }
}
