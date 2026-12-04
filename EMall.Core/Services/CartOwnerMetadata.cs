using EMall.Core.Exceptions;
using EMall.Core.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using static EMall.Core.Common.ServiceConstants.CartItemRelated;

namespace EMall.Core.Services
{
    /// <summary>
    ///  Defines method that returns the ID of the current user.
    /// </summary>
    public class CartOwnerMetadataService(IHttpContextAccessor httpContextAccessor) : ICartOwnerMetadata
    {
        // The name of the cart cookie.
        public const string CookieName = "CartCookie";

        // The HttpContex accessor for the current context/request.
        private readonly IHttpContextAccessor _httpContextAccessor 
            = httpContextAccessor;

        /// <summary>
        ///  Retirves the ID of the current logged in user 
        ///  from the cart cookie in the browser. 
        ///  If there are no logged in user in the cookie, then generates
        ///  new GUID as string.
        /// </summary>
        /// <returns>
        ///  The ID of the current logged user if any, or GUID for the current guest.
        /// </returns>
        public async Task<string> GetOwnerId()
        {
            var context = this._httpContextAccessor.HttpContext
                ?? throw new ServiceException(NullContextInContextAccessor);

            // Check if the user is logged in -> if true - retrieve his ID.
            if (context.User.Identity!.IsAuthenticated)
            {
                return context.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            }

            // Check for cached ID.
            if (context.Items["CachedUserId"] is string cachedUserId)
            {
                return cachedUserId;
            }

            // If no cookie with ID, create one..
            bool shouldAddCookie =
                context.Request.Cookies.TryGetValue(CookieName, out var id) is false ||
                Guid.TryParse(id, out _) is false;

            if (shouldAddCookie)
            {
                id = Guid.NewGuid().ToString();
                context.Response.Cookies.Append(CookieName, id, new()
                {
                    HttpOnly = true,
                    Secure = true,
                    IsEssential = true,
                    SameSite = SameSiteMode.Strict,
                    Expires = DateTimeOffset.UtcNow.AddDays(30)
                });
            }

            context.Items["CachedUserId"] = id;
            return id;
        }
    }
}