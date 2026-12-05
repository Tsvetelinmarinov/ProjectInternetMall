using EMall.Core.Services;
using EMall.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EMall.ViewComponents.CartCounter
{
    /// <summary>
    ///  This view component describes the counter 
    ///  after the shopping cart icon.
    /// </summary>
    public class CartCounterViewComponent(ICartService cartService) : ViewComponent
    {
        // Cart service.
        private readonly ICartService _cartService = cartService;


        public async Task<IViewComponentResult> InvokeAsync()
        {
            string? id = default; //=> The ID of the user/guest.

            if (this.User.Identity!.IsAuthenticated)
            {
                id = ((ClaimsPrincipal)this.User).FindFirstValue(ClaimTypes.NameIdentifier);
            }
            else if (
                this.Request.Cookies.TryGetValue(CartOwnerMetadataService.CookieName, out string? guestId)
                  && Guid.TryParse(guestId, out _)
            )
            {
                id = guestId;
            }

            // If id is still null here, there is no user and no guest ?
            int itemsCount;

            if (id is null)
            {
                itemsCount = 0;
            }
            else
            {
                var items 
                    = await this._cartService.GetAllAsync(id);

                itemsCount = items.Count();
            }

            return View(itemsCount);
        }
    }
}