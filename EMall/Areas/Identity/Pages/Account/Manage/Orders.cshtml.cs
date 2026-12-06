using EMall.Data;
using EMall.Data.DatabaseContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace EMall.Areas.Identity.Pages.Account.Manage;

[Authorize]
public class OrdersModel(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext dbContext) : PageModel
{
    public IReadOnlyList<CustomerOrder> Orders { get; private set; } = [];
    public bool HasEmail { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return NotFound($"Unable to load user with ID '{userManager.GetUserId(User)}'.");
        }

        var email = await userManager.GetEmailAsync(user);
        if (string.IsNullOrWhiteSpace(email))
        {
            return Page();
        }

        HasEmail = true;
        var normalizedEmail = email.Trim().ToUpperInvariant();
        Orders = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.CustomerEmail.ToUpper() == normalizedEmail)
            .OrderByDescending(order => order.CreatedOn)
            .Select(order => new CustomerOrder(
                order.OrderId,
                order.CreatedOn,
                order.Status,
                order.TotalPrice))
            .ToListAsync();

        return Page();
    }

    public sealed record CustomerOrder(int OrderId, DateTime CreatedOn, string? Status, decimal TotalPrice);
}
