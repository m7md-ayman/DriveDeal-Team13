using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public sealed class AccountWelcomeModel : PageModel
{
    private readonly DatabaseStore store;

    public AccountWelcomeModel(DatabaseStore databaseStore)
    {
        store = databaseStore;
    }

    public string AccountName { get; private set; } = "";
    public string AccountRole { get; private set; } = "";
    public string? DatabaseError { get; private set; }
    public IActionResult OnGet()
    {
        AccountRole = HttpContext.Session.GetString("UserRole") ?? "";
        if (AccountRole is not ("Customer" or "Admin" or "Sales_Agent") || !int.TryParse(HttpContext.Session.GetString("UserId"), out var userId)) return RedirectToPage("/Login");
        try
        {
            AccountName = store.GetActiveAccountName(userId, AccountRole) ?? "";
            if (string.IsNullOrWhiteSpace(AccountName)) return RedirectToPage("/Login");
        }
        catch { DatabaseError = "DriveDeal could not connect to the Test database. Check the connection settings and SQL Server availability, then try again."; }
        return Page();
    }
}
