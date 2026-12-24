using EMall.Data.EntityModels;
using EMall.Data.Exceptions;
using EMall.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace EMall.Tests;

[TestFixture]
public sealed class CartRepositoryTests
{
    private RepositoryTestDatabase _database = null!;
    private CartRepository _repository = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new RepositoryTestDatabase();
        await _database.InitializeAsync();
        _repository = new CartRepository(_database.Context);
    }

    [TearDown]
    public async Task TearDown() => await _database.DisposeAsync();

    [Test]
    public async Task GetAllAsync_ReturnsOnlyOwnerItemsWithProducts()
    {
        var firstProduct = await AddProductAsync("One", 2);
        var secondProduct = await AddProductAsync("Two", 5);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "alice", ProductId = firstProduct.ProductId, Product = firstProduct, Quantity = 2 },
            new CartItem { OwnerId = "bob", ProductId = secondProduct.ProductId, Product = secondProduct, Quantity = 1 });
        await _database.Context.SaveChangesAsync();

        var items = (await _repository.GetAllAsync("alice")).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Count.EqualTo(1));
            Assert.That(items[0].OwnerId, Is.EqualTo("alice"));
            Assert.That(items[0].Product?.ProductName, Is.EqualTo("One"));
            Assert.That(_database.Context.Entry(items[0]).State, Is.EqualTo(EntityState.Detached));
        });
    }

    [Test]
    public async Task AddAsync_NewProduct_CreatesCartItem()
    {
        var product = await AddProductAsync("New product", 10);

        await _repository.AddAsync("alice", product.ProductId, 3);

        var item = await _database.Context.CartItems.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(item.OwnerId, Is.EqualTo("alice"));
            Assert.That(item.ProductId, Is.EqualTo(product.ProductId));
            Assert.That(item.Quantity, Is.EqualTo(3));
        });
    }

    [Test]
    public async Task AddAsync_ExistingProduct_IncrementsQuantity()
    {
        var product = await AddProductAsync("Existing product", 10);
        _database.Context.CartItems.Add(new CartItem { OwnerId = "alice", ProductId = product.ProductId, Quantity = 2 });
        await _database.Context.SaveChangesAsync();

        await _repository.AddAsync("alice", product.ProductId, 4);

        Assert.That((await _database.Context.CartItems.SingleAsync()).Quantity, Is.EqualTo(6));
    }

    [Test]
    public async Task AddAsync_QuantityExceedingStock_ReturnsFalseAndLeavesCartUnchanged()
    {
        var product = await AddProductAsync("Limited product", 10);
        product.StockQuantity = 3;
        await _database.Context.SaveChangesAsync();

        var firstAdd = await _repository.AddAsync("alice", product.ProductId, 2);
        var secondAdd = await _repository.AddAsync("alice", product.ProductId, 2);

        Assert.Multiple(() =>
        {
            Assert.That(firstAdd, Is.True);
            Assert.That(secondAdd, Is.False);
            Assert.That(_database.Context.CartItems.Single().Quantity, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task UpdateQuantityAsync_QuantityExceedingStock_ReturnsFalseAndKeepsCurrentQuantity()
    {
        var product = await AddProductAsync("Update limited product", 10);
        product.StockQuantity = 4;
        _database.Context.CartItems.Add(new CartItem
        {
            OwnerId = "alice",
            ProductId = product.ProductId,
            Quantity = 2
        });
        await _database.Context.SaveChangesAsync();

        var updated = await _repository.UpdateQuantityAsync("alice", product.ProductId, 5);

        Assert.Multiple(() =>
        {
            Assert.That(updated, Is.False);
            Assert.That(_database.Context.CartItems.Single().Quantity, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task RemoveAsync_ExistingItem_DeletesOnlyThatOwnerItem()
    {
        var product = await AddProductAsync("Shared product", 10);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "alice", ProductId = product.ProductId, Quantity = 1 },
            new CartItem { OwnerId = "bob", ProductId = product.ProductId, Quantity = 2 });
        await _database.Context.SaveChangesAsync();

        await _repository.RemoveAsync("alice", product.ProductId);

        var remaining = await _database.Context.CartItems.ToListAsync();
        Assert.That(remaining.Select(item => item.OwnerId), Is.EqualTo(new[] { "bob" }));
    }

    [Test]
    public void RemoveAsync_MissingItem_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.RemoveAsync("alice", 404));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }

    [Test]
    public async Task UpdateQuantityAsync_ChangesOnlyMatchingItem()
    {
        var product = await AddProductAsync("Shared product", 10);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "alice", ProductId = product.ProductId, Quantity = 1 },
            new CartItem { OwnerId = "bob", ProductId = product.ProductId, Quantity = 2 });
        await _database.Context.SaveChangesAsync();

        await _repository.UpdateQuantityAsync("alice", product.ProductId, 8);

        var quantities = await _database.Context.CartItems.OrderBy(item => item.OwnerId).Select(item => item.Quantity).ToListAsync();
        Assert.That(quantities, Is.EqualTo(new[] { 8, 2 }));
    }

    [Test]
    public async Task ClearAsync_RemovesOnlyTheSpecifiedOwnersItems()
    {
        var firstProduct = await AddProductAsync("First", 10);
        var secondProduct = await AddProductAsync("Second", 15);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "alice", ProductId = firstProduct.ProductId, Quantity = 1 },
            new CartItem { OwnerId = "alice", ProductId = secondProduct.ProductId, Quantity = 1 },
            new CartItem { OwnerId = "bob", ProductId = firstProduct.ProductId, Quantity = 1 });
        await _database.Context.SaveChangesAsync();

        await _repository.ClearAsync("alice");

        Assert.That(await _database.Context.CartItems.Select(item => item.OwnerId).ToListAsync(), Is.EqualTo(new[] { "bob" }));
    }

    [Test]
    public async Task MergeAsync_TransfersNewItemsAndCombinesDuplicates()
    {
        var sharedProduct = await AddProductAsync("Shared", 10);
        var guestOnlyProduct = await AddProductAsync("Guest only", 15);
        _database.Context.CartItems.AddRange(
            new CartItem { OwnerId = "guest", ProductId = sharedProduct.ProductId, Quantity = 2 },
            new CartItem { OwnerId = "guest", ProductId = guestOnlyProduct.ProductId, Quantity = 3 },
            new CartItem { OwnerId = "member", ProductId = sharedProduct.ProductId, Quantity = 4 });
        await _database.Context.SaveChangesAsync();

        await _repository.MergeAsync("guest", "member");

        var items = await _database.Context.CartItems.OrderBy(item => item.ProductId).ToListAsync();
        Assert.Multiple(() =>
        {
            Assert.That(items, Has.Count.EqualTo(2));
            Assert.That(items.Single(item => item.ProductId == sharedProduct.ProductId).Quantity, Is.EqualTo(6));
            Assert.That(items.Single(item => item.ProductId == guestOnlyProduct.ProductId).OwnerId, Is.EqualTo("member"));
            Assert.That(items.Single(item => item.ProductId == guestOnlyProduct.ProductId).Quantity, Is.EqualTo(3));
        });
    }

    private async Task<Product> AddProductAsync(string name, double price)
    {
        var category = new Category
        {
            CategoryName = $"Category {name}",
            CategoryDescription = "Test category description",
            Icon = "bi-grid",
            Color = "#123456"
        };
        var product = new Product { ProductName = name, Price = price, StockQuantity = 10, Category = category };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();
        return product;
    }
}

[TestFixture]
public sealed class ProductRepositoryTests
{
    private RepositoryTestDatabase _database = null!;
    private ProductRepository _repository = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new RepositoryTestDatabase();
        await _database.InitializeAsync();
        _repository = new ProductRepository(_database.Context);
    }

    [TearDown]
    public async Task TearDown() => await _database.DisposeAsync();

    [Test]
    public async Task GetAllForCategoryAsync_ReturnsOnlyMatchingCategoryWithImages()
    {
        var firstCategory = CreateCategory("First");
        var secondCategory = CreateCategory("Second");
        var expected = new Product { ProductName = "Expected", Category = firstCategory, Images = [new ProductImage { ImageUrl = "/expected.jpg", DisplayOrder = 1 }] };
        var excluded = new Product { ProductName = "Excluded", Category = secondCategory };
        _database.Context.Products.AddRange(expected, excluded);
        await _database.Context.SaveChangesAsync();

        var products = (await _repository.GetAllForCategoryAsync(firstCategory.CategoryId)).ToList();

        Assert.Multiple(() =>
        {
            Assert.That(products.Select(product => product.ProductName), Is.EqualTo(new[] { "Expected" }));
            Assert.That(products[0].Category?.CategoryName, Is.EqualTo("First"));
            Assert.That(products[0].Images.Single().ImageUrl, Is.EqualTo("/expected.jpg"));
            Assert.That(_database.Context.Entry(products[0]).State, Is.EqualTo(EntityState.Detached));
        });
    }

    [Test]
    public async Task FindWithDetailsByIdAsync_LoadsCategoryAndImages()
    {
        var product = new Product
        {
            ProductName = "Details product",
            Category = CreateCategory("Details"),
            Images = [new ProductImage { ImageUrl = "/details.jpg", DisplayOrder = 1 }]
        };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();

        var found = await _repository.FindWithDetailsByIdAsync(product.ProductId);

        Assert.Multiple(() =>
        {
            Assert.That(found.Category?.CategoryName, Is.EqualTo("Details"));
            Assert.That(found.Images.Single().ImageUrl, Is.EqualTo("/details.jpg"));
            Assert.That(_database.Context.Entry(found).State, Is.EqualTo(EntityState.Detached));
        });
    }

    [Test]
    public void FindWithDetailsByIdAsync_MissingProduct_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.FindWithDetailsByIdAsync(404));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }

    [Test]
    public async Task UpdateAsync_WithoutReplacingImages_PreservesExistingImagesAndReturnsNoOldUrls()
    {
        var product = new Product
        {
            ProductName = "Before",
            Description = "Before description",
            Price = 10,
            StockQuantity = 4,
            Category = CreateCategory("Before category"),
            Images = [new ProductImage { ImageUrl = "/keep.jpg", DisplayOrder = 1 }]
        };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();
        var update = new Product
        {
            ProductId = product.ProductId,
            ProductName = "After",
            Description = "After description",
            Price = 25,
            StockQuantity = 9,
            CategoryId = product.CategoryId,
            Claims = [new ProductClaim { ClaimName = "Color", ClaimValue = "Blue" }],
            Images = [new ProductImage { ImageUrl = "/ignored.jpg", DisplayOrder = 1 }]
        };

        var oldUrls = await _repository.UpdateAsync(update, replaceImages: false);
        var saved = await _database.Context.Products.Include(item => item.Images).SingleAsync(item => item.ProductId == product.ProductId);

        Assert.Multiple(() =>
        {
            Assert.That(oldUrls, Is.Empty);
            Assert.That(saved.ProductName, Is.EqualTo("After"));
            Assert.That(saved.Description, Is.EqualTo("After description"));
            Assert.That(saved.Price, Is.EqualTo(25));
            Assert.That(saved.StockQuantity, Is.EqualTo(9));
            Assert.That(saved.Images.Single().ImageUrl, Is.EqualTo("/keep.jpg"));
            Assert.That(saved.Claims.Single().ClaimValue, Is.EqualTo("Blue"));
        });
    }

    [Test]
    public async Task UpdateAsync_ReplacingImages_ReturnsOldUrlsAndStoresNewImages()
    {
        var product = new Product
        {
            ProductName = "Before",
            Category = CreateCategory("Update"),
            Images = [new ProductImage { ImageUrl = "/old.jpg", DisplayOrder = 1 }]
        };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();
        _database.Context.ChangeTracker.Clear();
        var update = new Product
        {
            ProductId = product.ProductId,
            ProductName = "After",
            CategoryId = product.CategoryId,
            Images = [new ProductImage { ImageUrl = "/new.jpg", DisplayOrder = 1 }]
        };

        var oldUrls = await _repository.UpdateAsync(update, replaceImages: true);

        Assert.Multiple(() =>
        {
            Assert.That(oldUrls, Is.EqualTo(new[] { "/old.jpg" }));
            Assert.That(_database.Context.ProductImages.Select(image => image.ImageUrl).ToList(), Is.EqualTo(new[] { "/new.jpg" }));
        });
    }

    [Test]
    public async Task DeleteAndReturnImageUrlsAsync_ReturnsImagesAndSoftDeletesProduct()
    {
        var product = new Product
        {
            ProductName = "Deleted",
            Category = CreateCategory("Delete"),
            Images =
            [
                new ProductImage { ImageUrl = "/one.jpg", DisplayOrder = 1 },
                new ProductImage { ImageUrl = "/two.jpg", DisplayOrder = 2 }
            ]
        };
        _database.Context.Products.Add(product);
        await _database.Context.SaveChangesAsync();

        var urls = await _repository.DeleteAndReturnImageUrlsAsync(product.ProductId);

        Assert.That(urls, Is.EqualTo(new[] { "/one.jpg", "/two.jpg" }));
        Assert.That(await _database.Context.Products.IgnoreQueryFilters().AnyAsync(item => item.ProductId == product.ProductId), Is.False);
    }

    private static Category CreateCategory(string name) => new()
    {
        CategoryName = name,
        CategoryDescription = "Test category description",
        Icon = "bi-grid",
        Color = "#123456"
    };
}

[TestFixture]
public sealed class CategoryRepositoryTests
{
    private RepositoryTestDatabase _database = null!;
    private CategoryRepository _repository = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new RepositoryTestDatabase();
        await _database.InitializeAsync();
        _repository = new CategoryRepository(_database.Context);
    }

    [TearDown]
    public async Task TearDown() => await _database.DisposeAsync();

    [Test]
    public async Task GetAllCategoriesAsync_IncludesProductsAndTheirImages()
    {
        var category = new Category
        {
            CategoryName = "Garden",
            CategoryDescription = "Garden equipment",
            Icon = "bi-flower1",
            Color = "#126712",
            Products = [new Product
            {
                ProductName = "Shovel",
                Images = [new ProductImage { ImageUrl = "/shovel.jpg", DisplayOrder = 1 }]
            }]
        };
        _database.Context.Categories.Add(category);
        await _database.Context.SaveChangesAsync();

        var categories = await _repository.GetAllCategoriesAsync();
        var actual = new List<Category>();
        await foreach (var item in categories)
        {
            actual.Add(item);
        }

        var expectedCategory = actual.Single(item => item.CategoryName == "Garden");
        Assert.Multiple(() =>
        {
            Assert.That(expectedCategory.Products!.Single(product => product.ProductName == "Shovel").Images.Single().ImageUrl, Is.EqualTo("/shovel.jpg"));
            Assert.That(_database.Context.Entry(expectedCategory).State, Is.EqualTo(EntityState.Detached));
        });
    }

    [Test]
    public async Task FindByNameAsync_FindsCategoryWithProductImages()
    {
        _database.Context.Categories.Add(new Category
        {
            CategoryName = "Books",
            CategoryDescription = "Printed books",
            Icon = "bi-book",
            Color = "#222222",
            Products = [new Product
            {
                ProductName = "Novel",
                Images = [new ProductImage { ImageUrl = "/novel.jpg", DisplayOrder = 1 }]
            }]
        });
        await _database.Context.SaveChangesAsync();

        var category = await _repository.FindByName("Books");

        Assert.That(category.Products!.Single().Images.Single().ImageUrl, Is.EqualTo("/novel.jpg"));
    }

    [Test]
    public void FindByNameAsync_UnknownCategory_ThrowsDatabaseException()
    {
        var exception = Assert.CatchAsync<Exception>(() => _repository.FindByName("missing"));
        Assert.That(exception!.GetType().Name, Is.EqualTo("DbException"));
    }
}
