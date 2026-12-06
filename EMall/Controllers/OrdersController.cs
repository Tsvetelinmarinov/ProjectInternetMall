using EMall.Areas.Administration.ViewModels.Order;
using EMall.Areas.Administration.ViewModels.Order.Common;
using EMall.Areas.Administration.ViewModels.OrderProduct;
using EMall.Core.ServiceModels;
using EMall.Core.Services.Interfaces;
using EMall.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EMall.Controllers
{
    [Authorize]
    public class OrdersController(IOrderService orderService) : CoreController
    {
        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var orderServiceModel = await orderService.FindOrderById(id);

            var orderViewModel = new OrderViewModel
            {
                OrderId = orderServiceModel.OrderId,
                CustomerName = orderServiceModel.CustomerName,
                CustomerEmail = orderServiceModel.CustomerEmail,
                AddressForShipping = orderServiceModel.AddressForShipping,
                Status = Enum.Parse<OrderStatus>(orderServiceModel.Status),
                CreatedOn = orderServiceModel.CreatedOn,
                TotalPrice = orderServiceModel.TotalPrice,
                PaymentMethod = orderServiceModel.PaymentMethod,
                Products = MapProducts(orderServiceModel.Products)
            };

            return View(orderViewModel);
        }

        /// <summary>
        ///  Helpers functions that map collection of 
        ///  OrderProductServiceModels to OrderProductViewModels.
        /// </summary>
        /// <param name="products">
        ///  The OrderProduct service models.
        /// </param>
        /// <returns>
        ///  Collection of <see cref="OrderProductViewModel"/> mapped from the service models.
        /// </returns>
        private static List<OrderProductViewModel>? MapProducts(IEnumerable<OrderProductServiceModel>? products)
            => products?.Select(orderProduct => new OrderProductViewModel
            {
                OrderId = orderProduct.OrderId,
                ProductId = orderProduct.ProductId,
                Quantity = orderProduct.Quantity,
                Product = orderProduct.Product is null
                    ? null
                    : new ProductViewModel
                    {
                        ProductName = orderProduct.Product.ProductName,
                        Description = orderProduct.Product.Description!,
                        ImageUrls = orderProduct.Product.ImageUrls,
                        Claims = orderProduct.Product.Claims.Select(claim => new ProductClaimViewModel
                        {
                            ClaimName = claim.ClaimName,
                            ClaimValue = claim.ClaimValue
                        }),
                        Price = orderProduct.Product.Price,
                        Category = orderProduct.Product.Category is null
                            ? null!
                            : new CategoryViewModel
                            {
                                CategoryName = orderProduct.Product.Category.CategoryName,
                                CategoryDescription = orderProduct.Product.Category.CategoryDescription,
                                Icon = orderProduct.Product.Category.Icon,
                                Color = orderProduct.Product.Category.Color
                            }
                    }
            }).ToList();
    }
}