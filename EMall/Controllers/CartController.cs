using AutoMapper;
using EMall.Core.Services.Interfaces;
using EMall.Exceptions;
using EMall.ViewModels;
using Microsoft.AspNetCore.Mvc;
using static EMall.Constants.WebConstants.CartItemController;

namespace EMall.Controllers
{
    /// <summary>
    ///  Provides endpoints for the shopping cart.
    /// </summary>
    public class CartController(
        ICartService cartService,
        ICartOwnerMetadata cartOwnerMetadata, 
        IMapper autoMapper
    ) : CoreController
    {
        #region PrivateFields

        // Service for the cart.
        private readonly ICartService _cartService = cartService;

        // Provides cart onwer(guest or user) ID.
        private readonly ICartOwnerMetadata _cartOwnerMetadata = cartOwnerMetadata;

        // AutoMapper for mapping CartItemServiceModel -> CartItemViewModel.
        private readonly IMapper _autoMapper = autoMapper;

        #endregion

        #region Endpoints

        public async Task<IActionResult> Index()
        {
            var cartItemServiceModels
                = await this._cartService.GetAllAsync(await this._cartOwnerMetadata.GetOwnerId());

            var cartItemViewModels =
                this._autoMapper.Map<IEnumerable<CartItemViewModel>>(cartItemServiceModels)
                 ?? throw new WebException(UnableToMapCartItemServiceModelsToCartItemViewModels);

            return View(cartItemViewModels);
        }

        #endregion
    }
}