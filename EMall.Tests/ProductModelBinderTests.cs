using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Primitives;
using EMall.ViewModels;
using EMall.ViewModels.ModelBinders;

namespace EMall.Tests;

[TestFixture]
public sealed class ProductModelBinderTests
{
    [Test]
    public async Task BindModelAsync_BindsBaseFieldsAndEightClaimPairs()
    {
        var bindingContext = CreateBindingContext(ValidValues());

        await new ProductViewModelModelBinder().BindModelAsync(bindingContext);

        var model = (ProductViewModel)bindingContext.Result.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(bindingContext.Result.IsModelSet, Is.True);
            Assert.That(model.ProductName, Is.EqualTo("Desk lamp"));
            Assert.That(model.Description, Is.EqualTo("Adjustable lamp"));
            Assert.That(model.Price, Is.EqualTo(24.5));
            Assert.That(model.StockQuantity, Is.EqualTo(12));
            Assert.That(model.Category.CategoryName, Is.EqualTo("Lighting"));
            Assert.That(model.Claims.Count(), Is.EqualTo(8));
            Assert.That(model.Claims.First().ClaimName, Is.EqualTo("Feature 0"));
            Assert.That(model.Claims.Last().ClaimValue, Is.EqualTo("Value 7"));
            Assert.That(bindingContext.ModelState.IsValid, Is.True);
        });
    }

    [Test]
    public async Task BindModelAsync_InvalidPrice_AddsModelErrorAndUsesParsedDefault()
    {
        var values = ValidValues();
        values["Price"] = "not-a-price";
        var bindingContext = CreateBindingContext(values);

        await new ProductViewModelModelBinder().BindModelAsync(bindingContext);

        var model = (ProductViewModel)bindingContext.Result.Model!;
        Assert.Multiple(() =>
        {
            Assert.That(model.Price, Is.Zero);
            Assert.That(bindingContext.ModelState.IsValid, Is.False);
            Assert.That(bindingContext.ModelState.ErrorCount, Is.GreaterThanOrEqualTo(1));
        });
    }

    [Test]
    public async Task BindModelAsync_MissingBaseFieldsAndClaimParts_AddsErrorsWithoutThrowing()
    {
        var bindingContext = CreateBindingContext(new Dictionary<string, string>());

        await new ProductViewModelModelBinder().BindModelAsync(bindingContext);

        Assert.Multiple(() =>
        {
            Assert.That(bindingContext.Result.IsModelSet, Is.True);
            Assert.That(bindingContext.ModelState.IsValid, Is.False);
            Assert.That(bindingContext.ModelState.ErrorCount, Is.GreaterThan(0));
        });
    }

    private static ModelBindingContext CreateBindingContext(IDictionary<string, string> values)
    {
        var httpContext = new DefaultHttpContext();
        var valueDictionary = values.ToDictionary(pair => pair.Key, pair => new StringValues(pair.Value));
        IValueProvider valueProvider = new FormValueProvider(
            BindingSource.Form,
            new FormCollection(valueDictionary),
            CultureInfo.InvariantCulture);
        var metadataProvider = new EmptyModelMetadataProvider();
        var actionContext = new ActionContext(httpContext, new Microsoft.AspNetCore.Routing.RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());

        return DefaultModelBindingContext.CreateBindingContext(
            actionContext,
            valueProvider,
            metadataProvider.GetMetadataForType(typeof(ProductViewModel)),
            bindingInfo: null,
            modelName: string.Empty);
    }

    private static Dictionary<string, string> ValidValues()
    {
        var values = new Dictionary<string, string>
        {
            ["ProductName"] = "Desk lamp",
            ["Description"] = "Adjustable lamp",
            ["Price"] = "24.5",
            ["StockQuantity"] = "12",
            ["Category.CategoryName"] = "Lighting"
        };

        for (var index = 0; index < 8; index++)
        {
            values[$"Claims[{index}].ClaimName"] = $"Feature {index}";
            values[$"Claims[{index}].ClaimValue"] = $"Value {index}";
        }

        return values;
    }
}
