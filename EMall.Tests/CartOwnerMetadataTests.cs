using System.Security.Claims;
using EMall.Core.Exceptions;
using EMall.Core.Services;
using Microsoft.AspNetCore.Http;

namespace EMall.Tests;

[TestFixture]
public sealed class CartOwnerMetadataTests
{
    [Test]
    public async Task GetOwnerId_NoHttpContext_ThrowsServiceException()
    {
        var accessor = new HttpContextAccessor();
        var service = new CartOwnerMetadataService(accessor);

        Assert.ThrowsAsync<ServiceException>(() => service.GetOwnerId());
    }

    [Test]
    public async Task GetOwnerId_AuthenticatedUser_ReturnsIdentityId()
    {
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, "member-123")],
                authenticationType: "test"))
        };
        var service = CreateService(context);

        var ownerId = await service.GetOwnerId();

        Assert.That(ownerId, Is.EqualTo("member-123"));
        Assert.That(context.Response.Headers.ContainsKey("Set-Cookie"), Is.False);
    }

    [Test]
    public async Task GetOwnerId_CachedGuestId_ReturnsCachedValueWithoutCookieWrite()
    {
        var context = new DefaultHttpContext();
        context.Items["CachedUserId"] = "cached-guest";
        var service = CreateService(context);

        var ownerId = await service.GetOwnerId();

        Assert.That(ownerId, Is.EqualTo("cached-guest"));
        Assert.That(context.Response.Headers.ContainsKey("Set-Cookie"), Is.False);
    }

    [Test]
    public async Task GetOwnerId_ValidGuestCookie_ReturnsAndCachesCookieValue()
    {
        var guestId = Guid.NewGuid().ToString();
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{CartOwnerMetadataService.CookieName}={guestId}";
        var service = CreateService(context);

        var ownerId = await service.GetOwnerId();

        Assert.Multiple(() =>
        {
            Assert.That(ownerId, Is.EqualTo(guestId));
            Assert.That(context.Items["CachedUserId"], Is.EqualTo(guestId));
            Assert.That(context.Response.Headers.ContainsKey("Set-Cookie"), Is.False);
        });
    }

    [Test]
    public async Task GetOwnerId_MissingGuestCookie_GeneratesAndSetsSecureCookie()
    {
        var context = new DefaultHttpContext();
        var service = CreateService(context);

        var ownerId = await service.GetOwnerId();
        var cookieHeader = context.Response.Headers.SetCookie.ToString();

        Assert.Multiple(() =>
        {
            Assert.That(Guid.TryParse(ownerId, out _), Is.True);
            Assert.That(context.Items["CachedUserId"], Is.EqualTo(ownerId));
            Assert.That(cookieHeader, Does.Contain($"{CartOwnerMetadataService.CookieName}={ownerId}"));
            Assert.That(cookieHeader, Does.Contain("httponly"));
            Assert.That(cookieHeader, Does.Contain("secure"));
            Assert.That(cookieHeader, Does.Contain("samesite=strict"));
        });
    }

    [Test]
    public async Task GetOwnerId_InvalidGuestCookie_ReplacesItWithValidGuid()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = $"{CartOwnerMetadataService.CookieName}=not-a-guid";
        var service = CreateService(context);

        var ownerId = await service.GetOwnerId();

        Assert.That(Guid.TryParse(ownerId, out _), Is.True);
        Assert.That(context.Response.Headers.SetCookie.ToString(), Does.Contain($"{CartOwnerMetadataService.CookieName}={ownerId}"));
    }

    private static CartOwnerMetadataService CreateService(HttpContext context) =>
        new(new HttpContextAccessor { HttpContext = context });
}
