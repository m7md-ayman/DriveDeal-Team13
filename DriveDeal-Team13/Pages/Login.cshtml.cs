using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public sealed class LoginModel(DatabaseStore store) : PageModel
{
    [BindProperty, Required, StringLength(50)] public string Username { get; set; } = "";
    [BindProperty, Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public string? ErrorMessage { get; private set; }
    public string? DatabaseError { get; private set; }
    public int CarsSold { get; private set; }
    public decimal Revenue { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (HttpContext.Session.GetString("UserRole") == "Owner") return RedirectToPage("/Owner/Dashboard");
        if (HttpContext.Session.GetString("UserRole") == "Admin")
            return RedirectToPage("/Admin/Dashboard");
        if (HttpContext.Session.GetString("UserRole") == "Sales_Agent")
            return RedirectToPage("/Agent/Dashboard");

        if (HttpContext.Session.GetString("UserRole") == "Customer")
            return RedirectToPage("/AccountWelcome");
        try { var summary = await store.GetLoginSummaryAsync(cancellationToken); CarsSold = summary.CarsSold; Revenue = summary.Revenue; }
        catch { DatabaseError = "DriveDeal could not connect to the Test database. Check the connection settings and SQL Server availability, then try again."; }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return Page();
        try
        {
            var account = await store.FindAccountAsync(Username.Trim(), cancellationToken);
            if (account?.Status == "Suspended")
            {
                ErrorMessage = "This account is suspended.";
                return Page();
            }
            if (account is null || account.Status != "Active" || string.IsNullOrEmpty(account.Role) || !PasswordMatches(account))
            {
                ErrorMessage = "Those details did not match an active account.";
                return Page();
            }

            HttpContext.Session.SetString("UserId", account.UserId.ToString());
            HttpContext.Session.SetString("UserName", account.FullName);
            HttpContext.Session.SetString("Username", account.Username);
            HttpContext.Session.SetString("UserRole", account.Role);
            if (account.Role == "Owner")
                return RedirectToPage("/Owner/Dashboard");

            if (account.Role == "Admin")
                return RedirectToPage("/Admin/Dashboard");

            if (account.Role == "Sales_Agent")
                return RedirectToPage("/Agent/Dashboard");

            return RedirectToPage("/AccountWelcome");
        }
        catch
        {
            DatabaseError = "DriveDeal could not connect to the Test database. Check the connection settings and SQL Server availability, then try again.";
            return Page();
        }
    }

    private bool PasswordMatches(AccountRecord account)
    {
        try
        {
            return CryptographicOperations.FixedTimeEquals(
                Convert.FromHexString(DatabaseStore.HashPassword(account.Username, Password)),
                Convert.FromHexString(account.PasswordHash));
        }
        catch (FormatException) { return false; }
    }
}
