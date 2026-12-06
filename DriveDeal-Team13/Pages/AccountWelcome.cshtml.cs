using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public sealed class AccountWelcomeModel(DatabaseStore store) : PageModel
{
    public string AccountName { get; private set; } = "";
    public string AccountRole { get; private set; } = "";
    public string? DatabaseError { get; private set; }
    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        AccountRole = HttpContext.Session.GetString("UserRole") ?? "";
        if (AccountRole is not ("Customer" or "Admin" or "Sales_Agent") || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId)) return RedirectToPage("/Login");
        try
        {
            AccountName = await store.GetActiveAccountNameAsync(userId, AccountRole, cancellationToken) ?? "";
            if (string.IsNullOrWhiteSpace(AccountName)) return RedirectToPage("/Login");
        }
        catch { DatabaseError = "DriveDeal could not connect to the Test database. Check the connection settings and SQL Server availability, then try again."; }
        return Page();
    }
}
