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
        public const string CookieName = "CartId";

        public string GetOwnerId()
        {
            var context = httpContextAccessor.HttpContext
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
                    SameSite = SameSiteMode.Lax,
                    Expires = DateTimeOffset.UtcNow.AddDays(30)
                });
            }

            context.Items["CachedUserId"] = id;
            return id;
        }
    }
}