using EMall.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace EMall.Areas.Administration.ViewComponents;

public sealed class AdminSidebarViewComponent(
    ICategoryService categoryService,
    IOrderService orderService
) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int? ordersCount = null, int? productsCount = null)
    {
        if (ordersCount is null || productsCount is null)
        {
            var categories = await categoryService.GetAllCategoriesAsync();
            var orders = await orderService.GetAllOrders("date", "asc");

            ordersCount ??= orders.Count();
            productsCount ??= categories.Sum(category => category.Products?.Count() ?? 0);
        }

        return View(new AdminSidebarViewModel(ordersCount.Value, productsCount.Value));
    }
}

public sealed record AdminSidebarViewModel(int OrdersCount, int ProductsCount);