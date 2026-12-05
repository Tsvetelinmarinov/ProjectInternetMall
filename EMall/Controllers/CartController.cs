using AutoMapper;
using EMall.Core.Services.Interfaces;

namespace EMall.Controllers
{
    /// <summary>
    ///  Provides endpoints for the shopping cart.
    /// </summary>
    public class CartController(
        ICartService cartService,
        ICartOwnerMetadata cartOwnerMetadata, //=> Provides cart onwer(guest or user) ID.
        IMapper autoMapper
    ) : CoreController
    {

    }
}