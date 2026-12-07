using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.Controllers;
using EMall.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EMall.Tests;

[TestFixture]
public sealed class ProductControllerTests
{
    private StubProductService _service = null!;
    private ProductsController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _service = new StubProductService();
        _controller = new ProductsController(_service, TestMapper.Create())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    [TearDown]
    public void TearDown() => _controller?.Dispose();

    [Test]
    public async Task LoadProducts_FiltersCaseInsensitivelyAndSortsByPriceDescending()
    {
        _service.Products =
        [
            CreateProduct(1, "Wireless Mouse", "Ergonomic device", 25),
            CreateProduct(2, "Wired Mouse", "Basic device", 10),
            CreateProduct(3, "Wireless Keyboard", "Compact keyboard", 45)
        ];

        var result = await _controller.LoadProducts(4, "  WIRELESS ", "price", "desc");
        var model = (ProductCatalogViewModel)((ViewResult)result).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(_service.LastCategoryId, Is.EqualTo(4));
            Assert.That(model.TotalItems, Is.EqualTo(2));
            Assert.That(model.Products.Select(product => product.ProductId), Is.EqualTo(new[] { 3, 1 }));
            Assert.That(_controller.ViewBag.SearchTerm, Is.EqualTo("WIRELESS"));
            Assert.That(_controller.ViewBag.SortDirectory, Is.EqualTo("desc"));
        });
    }

    [Test]
    public async Task LoadProducts_SearchesDescriptionWhenProductNameDoesNotMatch()
    {
        _service.Products =
        [
            CreateProduct(1, "Chair", "Solid oak frame", 65),
            CreateProduct(2, "Desk", "Metal frame", 120)
        ];

        var result = await _controller.LoadProducts(2, "OAK");
        var model = (ProductCatalogViewModel)((ViewResult)result).Model!;

        Assert.That(model.Products.Select(product => product.ProductId), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public async Task LoadProducts_PaginatesResultsAndClampsPageToValidRange()
    {
        _service.Products = Enumerable.Range(1, 23)
            .Select(id => CreateProduct(id, $"Item {id:00}", "Description", id))
            .ToList();

        var secondPageResult = await _controller.LoadProducts(1, page: 2);
        var secondPage = (ProductCatalogViewModel)((ViewResult)secondPageResult).Model!;
        var beyondLastPageResult = await _controller.LoadProducts(1, page: 99);
        var lastPage = (ProductCatalogViewModel)((ViewResult)beyondLastPageResult).Model!;

        Assert.Multiple(() =>
        {
            Assert.That(secondPage.TotalPages, Is.EqualTo(2));
            Assert.That(secondPage.CurrentPage, Is.EqualTo(2));
            Assert.That(secondPage.Products.Count(), Is.EqualTo(3));
            Assert.That(lastPage.CurrentPage, Is.EqualTo(2));
            Assert.That(lastPage.Products.Select(product => product.ProductId), Is.EqualTo(new[] { 21, 22, 23 }));
        });
    }

    [Test]
    public async Task LoadProducts_AjaxRequest_ReturnsResultsPartial()
    {
        _controller.Request.Headers.XRequestedWith = "XMLHttpRequest";

        var result = await _controller.LoadProducts(1);

        Assert.That(result, Is.TypeOf<PartialViewResult>());
        Assert.That(((PartialViewResult)result).ViewName, Is.EqualTo("_ProductSearchResults"));
    }

    [Test]
    public async Task Details_MapsRequestedProductToViewModel()
    {
        _service.ProductDetails = CreateProduct(17, "Camera", "Digital camera", 250);

        var result = await _controller.Details(17);

        Assert.Multiple(() =>
        {
            Assert.That(_service.LastProductId, Is.EqualTo(17));
            Assert.That(result, Is.TypeOf<ViewResult>());
            Assert.That(((ProductViewModel)((ViewResult)result).Model!).ProductName, Is.EqualTo("Camera"));
        });
    }

    private static ProductServiceModel CreateProduct(int id, string name, string description, double price) => new()
    {
        ProductId = id,
        ProductName = name,
        Description = description,
        Price = price,
        Category = new CategoryServiceModel
        {
            CategoryId = 1,
            CategoryName = "Test category",
            CategoryDescription = "Category description",
            Icon = "bi-grid",
            Color = "#123456"
        }
    };

    private sealed class StubProductService : IProductService
    {
        public IEnumerable<ProductServiceModel> Products { get; set; } = [];
        public ProductServiceModel ProductDetails { get; set; } = CreateProduct(1, "Default", "Default description", 1);
        public int? LastCategoryId { get; private set; }
        public int? LastProductId { get; private set; }

        public Task<IEnumerable<ProductServiceModel>> GetAllProductsForCategory(int categoryId)
        {
            LastCategoryId = categoryId;
            return Task.FromResult(Products);
        }

        public Task<ProductServiceModel> FindByIdAsync(int id)
        {
            LastProductId = id;
            return Task.FromResult(ProductDetails);
        }

        public Task<bool> AddAsync(ProductServiceModel? productServiceModel) => Task.FromResult(true);

        public Task<IEnumerable<string>> UpdateAsync(ProductServiceModel productServiceModel, bool replaceImages) => Task.FromResult<IEnumerable<string>>([]);

        public Task DeleteAsync(int id) => Task.CompletedTask;

        public Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id) => Task.FromResult<IEnumerable<string>>([]);
    }
}
