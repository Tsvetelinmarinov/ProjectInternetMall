using AutoMapper;
using EMall.Core.Services.Interfaces;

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
    }
}