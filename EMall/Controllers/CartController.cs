using AutoMapper;
using EMall.Core.Services.Interfaces;
using EMall.Exceptions;
using EMall.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using static EMall.Constants.WebConstants.CartItemController;

namespace EMall.Controllers
{
    /// <summary>
    ///  Provides endpoints for the shopping cart.
    /// </summary>
    public class CartController(
        ICartService cartService,
        IOrderService orderService,
        ICartOwnerMetadata cartOwnerMetadata, 
        IMapper autoMapper
    ) : CoreController
    {
        #region PrivateFields

        // Service for the cart.
        private readonly ICartService _cartService = cartService;

        // Service for the orders.
        private readonly IOrderService _orderService = orderService;

        // Provides cart onwer(guest or user) ID.
        private readonly ICartOwnerMetadata _cartOwnerMetadata = cartOwnerMetadata;

        // AutoMapper for mapping CartItemServiceModel -> CartItemViewModel.
        private readonly IMapper _autoMapper = autoMapper;

        // Checks if the current request is from client-side JS, so it`s AJAX.
        private bool IsAjaxRequest
            => this.Request.Headers.XRequestedWith == AJAX;

        #endregion
        #region Endpoints

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var ownerId = await this._cartOwnerMetadata.GetOwnerId();
            return View(await this.GetCartItemsAsync(ownerId));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAsync([FromQuery] int productId)
        {
            if (productId <= 0)
            {
                return BadRequest(new { message = InvalidProductID });
            }

            var ownerId = await this._cartOwnerMetadata.GetOwnerId();
            var added = await this._cartService.AddAsync(ownerId, productId, 1);
            if (!added)
            {
                return Conflict(new { message = "Няма достатъчно налични бройки от този продукт." });
            }

            return Ok(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            if (productId <= 0)
            {
                return BadRequest(new { message = InvalidProductID });
            }

            if (quantity is < 1 or > 100)
            {
                return BadRequest(new { message = InvalidQuantity });
            }

            var ownerId = await this._cartOwnerMetadata.GetOwnerId();
            var updated = await this._cartService.UpdateQuantityAsync(ownerId, productId, quantity);
            if (!updated)
            {
                const string message = "Избраното количество надвишава наличността на продукта.";
                if (this.IsAjaxRequest)
                {
                    return Conflict(new { message });
                }

                this.TempData["CheckoutError"] = message;
                return RedirectToAction(nameof(Index));
            }

            if (this.IsAjaxRequest is false)
            {
                return RedirectToAction(nameof(Index));
            }

            var cartItems = await this.GetCartItemsAsync(ownerId);
            var updatedItem = cartItems.FirstOrDefault(item => item.ProductId == productId);

            if (updatedItem?.Product is null)
            {
                return NotFound(new { message = ProductNotFoundInCart });
            }

            var cartTotal = cartItems.Sum(item => (item.Product?.Price ?? 0) * item.Quantity);
            var lineTotal = updatedItem.Product.Price * updatedItem.Quantity;

            return Ok(new
            {
                success = true,
                quantity = updatedItem.Quantity,
                lineTotal = lineTotal.ToString("C"),
                cartTotal = cartTotal.ToString("C")
            });
        }

        [HttpPost] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int productId)
        {
            if (productId <= 0)
            {
                return BadRequest(new { message = InvalidProductID });
            }

            var ownerId = await this._cartOwnerMetadata.GetOwnerId();
            await this._cartService.RemoveAsync(ownerId, productId);

            if (this.IsAjaxRequest is false)
            {
                return RedirectToAction(nameof(Index));
            }

            var cartItems = await this.GetCartItemsAsync(ownerId);
            var cartTotal = cartItems.Sum(item => (item.Product?.Price ?? 0) * item.Quantity);

            return Ok(new
            {
                success = true,
                itemCount = cartItems.Count,
                cartTotal = cartTotal.ToString("C")
            });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var ownerId = await this._cartOwnerMetadata.GetOwnerId();
            var cartItems = await this.GetCartItemsAsync(ownerId);

            if (cartItems.Count == 0)
            {
                return RedirectToAction(nameof(Index));
            }

            if (cartItems.Any(item => item.Product is null || item.Product.StockQuantity < item.Quantity))
            {
                this.TempData["CheckoutError"] = "Количеството в количката надвишава текущата наличност. Провери и коригирай количката.";
                return RedirectToAction(nameof(Index));
            }

            var profileEmail = this.User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(profileEmail))
            {
                return Forbid();
            }

            return View(new CheckoutViewModel
            {
                CartItems = cartItems,
                CustomerEmail = profileEmail
            });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SelectPaymentMethod([FromForm] CheckoutViewModel model)
        {
            var profileEmail = this.User.FindFirstValue(ClaimTypes.Email);
            ModelState.Remove(nameof(model.CustomerEmail));
            if (string.IsNullOrWhiteSpace(profileEmail))
            {
                ModelState.AddModelError(nameof(model.CustomerEmail), "В профила няма зададен имейл адрес.");
            }
            else
            {
                model.CustomerEmail = profileEmail.Trim();
            }

            var method = model.PaymentMethod?.Trim().ToLowerInvariant();

            var paymentLabel = method switch
            {
                "cash" => "Плащане в брой при доставка",
                "bank-transfer" => "Банков превод",
                "epay" => "Карта чрез ePay",
                "paypal" => "PayPal",
                _ => null
            };

            if (paymentLabel is null)
            {
                ModelState.AddModelError(nameof(model.PaymentMethod), InvalidPayment);
            }

            var ownerId = await this._cartOwnerMetadata.GetOwnerId();

            if (ModelState.IsValid is false)
            {
                model.CartItems = await this.GetCartItemsAsync(ownerId);

                if (model.CartItems.Count == 0)
                {
                    return RedirectToAction(nameof(Index));
                }

                return View("Checkout", model);
            }

            var orderId = await this._orderService.CreateFromCart(
                ownerId,
                model.CustomerName.Trim(),
                model.CustomerEmail.Trim(),
                model.AddressForShipping.Trim(),
                method!
            );

            if (orderId is null)
            {
                this.TempData["CheckoutError"]
                    = "Поръчката не е създадена. Проверете наличността и количествата в количката.";

                return RedirectToAction(nameof(Index));
            }

            this.TempData["OrderConfirmationMessage"] = method switch
            {
                "cash" => "Поръчката е записана със статус „чакаща“. Плащането е при доставка.",
                "bank-transfer" => "Поръчката е записана със статус „чакаща“. Банковият превод още не е потвърден.",
                _ => "Поръчката е записана със статус „чакаща“. Онлайн плащането не е извършено."
            };

            return RedirectToAction(nameof(OrderConfirmation), new { orderId });
        }

        [HttpGet]
        public IActionResult OrderConfirmation([FromQuery] int orderId)
        {
            if (orderId <= 0)
            {
                return NotFound();
            }

            ViewBag.OrderId = orderId;
            ViewBag.ConfirmationMessage = this.TempData["OrderConfirmationMessage"]
                ?? "Поръчката е записана.";

            return View();
        }

        #endregion
        #region Private Functionality

        private async Task<List<CartItemViewModel>> GetCartItemsAsync(string ownerId)
        {
            var cartItemServiceModels 
                = await this._cartService.GetAllAsync(ownerId);

            return this._autoMapper.Map<List<CartItemViewModel>>(cartItemServiceModels)
                ?? throw new WebException(UnableToMapCartItemServiceModelsToCartItemViewModels);
        }

        #endregion
    }
}