using AutoMapper;
using EMall.Core.Exceptions;
using EMall.Core.ServiceModels;
using EMall.Core.Services;
using EMall.Data.EntityModels;
using EMall.Data.Repositories.Interfaces;
using EMall.Data.Repositories.Interfaces.Base;

namespace EMall.Tests;

[TestFixture]
public sealed class ProductServiceTests
{
    private RecordingProductRepository _repository = null!;
    private ProductService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new RecordingProductRepository();
        _service = new ProductService(_repository, TestMapper.Create());
    }

    [TestCase(1)]
    [TestCase(6)]
    public async Task GetAllProductsForCategory_ValidCategory_MapsAndForwardsProducts(int categoryId)
    {
        _repository.CategoryProducts =
        [
            new Product
            {
                ProductId = 9,
                ProductName = "Phone",
                Description = "Smart phone",
                Price = 349,
                CategoryId = categoryId,
                Images = [new ProductImage { ImageUrl = "/phone.jpg", DisplayOrder = 1 }]
            }
        ];

        var products = (await _service.GetAllProductsForCategory(categoryId)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastCategoryId, Is.EqualTo(categoryId));
            Assert.That(products, Has.Count.EqualTo(1));
            Assert.That(products[0].ProductName, Is.EqualTo("Phone"));
            Assert.That(products[0].ImageUrls, Is.EqualTo(new[] { "/phone.jpg" }));
        });
    }

    [TestCase(0)]
    [TestCase(7)]
    public void GetAllProductsForCategory_OutOfRange_Throws(int categoryId)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.GetAllProductsForCategory(categoryId));
        Assert.That(_repository.GetCategoryCalls, Is.Zero);
    }

    [Test]
    public async Task AddAsync_MapsEntityAndDoesNotAttachExistingCategory()
    {
        var result = await _service.AddAsync(CreateProductModel());

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(_repository.AddedProduct, Is.Not.Null);
            Assert.That(_repository.AddedProduct!.CategoryId, Is.EqualTo(4));
            Assert.That(_repository.AddedProduct.Category, Is.Null);
            Assert.That(_repository.AddedProduct.Images.Select(image => image.ImageUrl), Is.EqualTo(new[] { "/a.jpg" }));
        });
    }

    [Test]
    public void AddAsync_NullModel_ThrowsServiceException()
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.AddAsync(null));
    }

    [Test]
    public async Task AddAsync_RepositoryFailure_ReturnsFalse()
    {
        _repository.ThrowOnAdd = true;

        var result = await _service.AddAsync(CreateProductModel());

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task UpdateAsync_MapsCategoryClaimsAndImageReplacementFlag()
    {
        _repository.UpdatedImageUrls = ["/old.jpg"];
        var model = CreateProductModel();
        model.Claims = [new ProductClaimServiceModel { ClaimName = "Color", ClaimValue = "Black" }];

        var oldImages = await _service.UpdateAsync(model, replaceImages: true);

        Assert.Multiple(() =>
        {
            Assert.That(oldImages, Is.EqualTo(new[] { "/old.jpg" }));
            Assert.That(_repository.UpdatedProduct!.CategoryId, Is.EqualTo(4));
            Assert.That(_repository.UpdatedProduct.Category, Is.Not.Null);
            Assert.That(_repository.UpdatedProduct.Claims, Has.Count.EqualTo(1));
            Assert.That(_repository.UpdatedProduct.Claims[0].ClaimName, Is.EqualTo("Color"));
            Assert.That(_repository.LastReplaceImages, Is.True);
        });
    }

    [Test]
    public void UpdateAsync_NullModel_ThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _service.UpdateAsync(null!, false));
    }

    [Test]
    public void UpdateAsync_MissingCategory_ThrowsServiceException()
    {
        var model = CreateProductModel();
        model.Category = null;

        Assert.ThrowsAsync<ServiceException>(() => _service.UpdateAsync(model, false));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void DeleteAsync_InvalidId_ThrowsAndDoesNotCallRepository(int productId)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.DeleteAsync(productId));
        Assert.That(_repository.DeleteCalls, Is.Zero);
    }

    [Test]
    public async Task DeleteAsync_ValidId_IsForwarded()
    {
        await _service.DeleteAsync(22);

        Assert.That(_repository.LastDeletedId, Is.EqualTo(22));
        Assert.That(_repository.DeleteCalls, Is.EqualTo(1));
    }

    [TestCase(0)]
    [TestCase(-5)]
    public void DeleteAndReturnImageUrlsAsync_InvalidId_ThrowsAndDoesNotCallRepository(int productId)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.DeleteAndReturnImageUrlsAsync(productId));
        Assert.That(_repository.DeleteImageCalls, Is.Zero);
    }

    [Test]
    public async Task DeleteAndReturnImageUrlsAsync_ReturnsRepositoryImageUrls()
    {
        _repository.DeletedImageUrls = ["/one.jpg", "/two.jpg"];

        var urls = await _service.DeleteAndReturnImageUrlsAsync(3);

        Assert.That(urls, Is.EqualTo(new[] { "/one.jpg", "/two.jpg" }));
        Assert.That(_repository.LastDeletedId, Is.EqualTo(3));
    }

    [TestCase(0)]
    [TestCase(-2)]
    public void FindByIdAsync_InvalidId_ThrowsAndDoesNotCallRepository(int productId)
    {
        Assert.ThrowsAsync<ServiceException>(() => _service.FindByIdAsync(productId));
        Assert.That(_repository.FindCalls, Is.Zero);
    }

    [Test]
    public async Task FindByIdAsync_MapsProductDetails()
    {
        _repository.ProductDetails = new Product
        {
            ProductId = 8,
            ProductName = "Tablet",
            Description = "Portable device",
            Price = 520,
            Category = new Category
            {
                CategoryId = 2,
                CategoryName = "Electronics",
                CategoryDescription = "Devices",
                Icon = "bi-phone",
                Color = "#123456"
            },
            Images = [new ProductImage { ImageUrl = "/tablet.jpg", DisplayOrder = 1 }],
            Claims = [new ProductClaim { ClaimName = "Storage", ClaimValue = "128 GB" }]
        };

        var model = await _service.FindByIdAsync(8);

        Assert.Multiple(() =>
        {
            Assert.That(_repository.LastFoundId, Is.EqualTo(8));
            Assert.That(model.ProductName, Is.EqualTo("Tablet"));
            Assert.That(model.Category?.CategoryName, Is.EqualTo("Electronics"));
            Assert.That(model.ImageUrls, Is.EqualTo(new[] { "/tablet.jpg" }));
            Assert.That(model.Claims.Single().ClaimValue, Is.EqualTo("128 GB"));
        });
    }

    private static ProductServiceModel CreateProductModel() => new()
    {
        ProductId = 14,
        ProductName = "Camera",
        Description = "Digital camera",
        Price = 600,
        ImageUrls = ["/a.jpg"],
        Category = new CategoryServiceModel
        {
            CategoryId = 4,
            CategoryName = "Cameras",
            CategoryDescription = "Photography equipment",
            Icon = "bi-camera",
            Color = "#000000"
        }
    };

    private sealed class RecordingProductRepository : IProductRepository
    {
        public IEnumerable<Product> CategoryProducts { get; set; } = [];
        public Product? AddedProduct { get; private set; }
        public Product? UpdatedProduct { get; private set; }
        public Product ProductDetails { get; set; } = new() { ProductName = "Default" };
        public IEnumerable<string> UpdatedImageUrls { get; set; } = [];
        public IEnumerable<string> DeletedImageUrls { get; set; } = [];
        public int? LastCategoryId { get; private set; }
        public int? LastFoundId { get; private set; }
        public int? LastDeletedId { get; private set; }
        public bool LastReplaceImages { get; private set; }
        public bool ThrowOnAdd { get; set; }
        public int GetCategoryCalls { get; private set; }
        public int AddCalls { get; private set; }
        public int FindCalls { get; private set; }
        public int DeleteCalls { get; private set; }
        public int DeleteImageCalls { get; private set; }

        public Task<IEnumerable<Product>> GetAllForCategoryAsync(int categoryId)
        {
            LastCategoryId = categoryId;
            GetCategoryCalls++;
            return Task.FromResult(CategoryProducts);
        }

        public Task<Product> FindWithDetailsByIdAsync(int id)
        {
            LastFoundId = id;
            FindCalls++;
            return Task.FromResult(ProductDetails);
        }

        public Task<IEnumerable<string>> UpdateAsync(Product product, bool replaceImages)
        {
            UpdatedProduct = product;
            LastReplaceImages = replaceImages;
            return Task.FromResult(UpdatedImageUrls);
        }

        public Task<IEnumerable<string>> DeleteAndReturnImageUrlsAsync(int id)
        {
            LastDeletedId = id;
            DeleteImageCalls++;
            return Task.FromResult(DeletedImageUrls);
        }

        public Task<IQueryable<Product>> AllAsNoTracking() => Task.FromResult(Enumerable.Empty<Product>().AsQueryable());

        public Task AddAsync(Product entity)
        {
            AddCalls++;
            if (ThrowOnAdd)
            {
                throw new InvalidOperationException("Simulated repository failure.");
            }

            AddedProduct = entity;
            return Task.CompletedTask;
        }

        public Task<Product> FindByIdAsync(int id)
        {
            LastFoundId = id;
            FindCalls++;
            return Task.FromResult(ProductDetails);
        }

        public Task DeleteAsync(int id)
        {
            LastDeletedId = id;
            DeleteCalls++;
            return Task.CompletedTask;
        }
    }
}
