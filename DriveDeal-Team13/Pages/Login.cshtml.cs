using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public sealed class LoginModel : PageModel
{
    private readonly DatabaseStore store;

    public LoginModel(DatabaseStore databaseStore)
    {
        store = databaseStore;
    }

    [BindProperty]
    [Required]
    [StringLength(50)]
    public string Username { get; set; } = "";

    [BindProperty]
    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public string? ErrorMessage { get; private set; }
    public string? DatabaseError { get; private set; }
    public int CarsSold { get; private set; }
    public decimal Revenue { get; private set; }

    public IActionResult OnGet()
    {
        string? role = HttpContext.Session.GetString("UserRole");
        if (role == "Owner")
        {
            return RedirectToPage("/Owner/Dashboard");
        }
        else if (role == "Admin")
        {
            return RedirectToPage("/Admin/Dashboard");
        }
        else if (role == "Sales_Agent")
        {
            return RedirectToPage("/Agent/Dashboard");
        }
        else if (role == "Customer")
        {
            return RedirectToPage("/Customer/Dashboard");
        }

        try
        {
            LoginSummary summary = store.GetLoginSummary();
            CarsSold = summary.CarsSold;
            Revenue = summary.Revenue;
        }
        catch
        {
            DatabaseError = "DriveDeal could not connect to the Test database. Check the connection settings and SQL Server availability, then try again.";
        }

        return Page();
    }

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            AccountRecord? account = store.FindAccount(Username.Trim());
            if (account != null && account.Status == "Suspended")
            {
                ErrorMessage = "This account is suspended.";
                return Page();
            }

            if (account == null || account.Status != "Active" || string.IsNullOrEmpty(account.Role) || !PasswordMatches(account))
            {
                ErrorMessage = "Those details did not match an active account.";
                return Page();
            }

            HttpContext.Session.SetString("UserId", account.UserId.ToString());
            HttpContext.Session.SetString("UserName", account.FullName);
            HttpContext.Session.SetString("Username", account.Username);
            HttpContext.Session.SetString("UserRole", account.Role);

            if (account.Role == "Owner")
            {
                return RedirectToPage("/Owner/Dashboard");
            }
            else if (account.Role == "Admin")
            {
                return RedirectToPage("/Admin/Dashboard");
            }
            else if (account.Role == "Sales_Agent")
            {
                return RedirectToPage("/Agent/Dashboard");
            }
            else if (account.Role == "Customer")
            {
                return RedirectToPage("/Customer/Dashboard");
            }
            else
            {
                return RedirectToPage("/AccountWelcome");
            }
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
            byte[] enteredPassword = Convert.FromHexString(DatabaseStore.HashPassword(account.Username, Password));
            byte[] storedPassword = Convert.FromHexString(account.PasswordHash);
            return CryptographicOperations.FixedTimeEquals(enteredPassword, storedPassword);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}


