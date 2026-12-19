using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public sealed class SignUpModel : PageModel
{
    private readonly DatabaseStore store;

    public SignUpModel(DatabaseStore databaseStore)
    {
        store = databaseStore;
    }

    [BindProperty]
    [Required]
    [StringLength(50)]
    public string FirstName { get; set; } = "";

    [BindProperty]
    [Required]
    [StringLength(50)]
    public string LastName { get; set; } = "";

    [BindProperty]
    [Required]
    [StringLength(50, MinimumLength = 3)]
    public string Username { get; set; } = "";

    [BindProperty]
    [Required]
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = "";

    [BindProperty]
    [Phone]
    [StringLength(20)]
    public string Phone { get; set; } = "";

    [BindProperty]
    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";

    [BindProperty]
    [Required]
    [DataType(DataType.Password)]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = "";

    [BindProperty]
    public bool AgreeToTerms { get; set; }

    public string? DatabaseError { get; private set; }

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!AgreeToTerms)
        {
            ModelState.AddModelError(nameof(AgreeToTerms), "Please accept the account terms to continue.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var result = store.AddCustomer(FirstName.Trim(), LastName.Trim(), Username.Trim(), Email.Trim(), Phone, Password);
            if (!result.Success)
            {
                if (result.Conflict)
                {
                    ModelState.AddModelError(string.Empty, "That username, email, or phone number is already in use. If you left phone blank, enter a unique phone number; the current database has a unique constraint on Phone.");
                }

                return Page();
            }

            TempData["RegistrationMessage"] = $"Your customer account is ready, {FirstName}. Log in to continue.";
            return RedirectToPage("/Login");
        }
        catch
        {
            DatabaseError = "DriveDeal could not write to the Test database. Check that SQL Server is running and the connection settings are correct, then try again.";
            return Page();
        }
    }
}