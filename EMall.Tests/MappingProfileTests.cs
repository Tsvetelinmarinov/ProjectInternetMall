using EMall.Core.ServiceModels;
using EMall.Data.EntityModels;
using EMall.ViewModels;

namespace EMall.Tests;

[TestFixture]
public sealed class MappingProfileTests
{
    [Test]
    public void ProductMapping_OrdersImageUrlsByDisplayOrder()
    {
        var mapper = TestMapper.Create();
        var product = new Product
        {
            ProductId = 3,
            ProductName = "Laptop",
            StockQuantity = 7,
            Images =
            [
                new ProductImage { ImageUrl = "/second.jpg", DisplayOrder = 2 },
                new ProductImage { ImageUrl = "/first.jpg", DisplayOrder = 1 }
            ]
        };

        var model = mapper.Map<ProductServiceModel>(product);

        Assert.Multiple(() =>
        {
            Assert.That(model.ImageUrls, Is.EqualTo(new[] { "/first.jpg", "/second.jpg" }));
            Assert.That(model.StockQuantity, Is.EqualTo(7));
        });
    }

    [Test]
    public void ProductMapping_AssignsDisplayOrderWhenMappingImageUrlsToEntity()
    {
        var mapper = TestMapper.Create();
        var model = new ProductServiceModel
        {
            ProductName = "Laptop",
            StockQuantity = 9,
            ImageUrls = ["/first.jpg", "/second.jpg"]
        };

        var product = mapper.Map<Product>(model);

        Assert.Multiple(() =>
        {
            Assert.That(product.StockQuantity, Is.EqualTo(9));
            Assert.That(
                product.Images.OrderBy(image => image.DisplayOrder)
                    .Select(image => new { image.ImageUrl, image.DisplayOrder }),
                Is.EqualTo(new[]
                {
                    new { ImageUrl = "/first.jpg", DisplayOrder = 1 },
                    new { ImageUrl = "/second.jpg", DisplayOrder = 2 }
                }));
        });
    }

    [Test]
    public void ViewModelMappings_MapProductAndCategoryFieldsBothWays()
    {
        var mapper = TestMapper.Create();
        var category = new CategoryServiceModel
        {
            CategoryId = 8,
            CategoryName = "Home",
            CategoryDescription = "Home goods",
            Icon = "bi-house",
            Color = "#abcdef"
        };
        var product = new ProductServiceModel
        {
            ProductId = 9,
            ProductName = "Lamp",
            Description = "Desk lamp",
            Price = 19.5,
            Category = category
        };

        var productViewModel = mapper.Map<ProductViewModel>(product);
        var categoryViewModel = mapper.Map<CategoryViewModel>(category);
        var roundTripProduct = mapper.Map<ProductServiceModel>(productViewModel);

        Assert.Multiple(() =>
        {
            Assert.That(productViewModel.ProductId, Is.EqualTo(9));
            Assert.That(productViewModel.Category.CategoryName, Is.EqualTo("Home"));
            Assert.That(categoryViewModel.CategoryId, Is.EqualTo(8));
            Assert.That(roundTripProduct.ProductName, Is.EqualTo("Lamp"));
            Assert.That(roundTripProduct.Category?.Color, Is.EqualTo("#abcdef"));
        });
    }
}
