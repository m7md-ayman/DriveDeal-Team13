using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class ProfileModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    public AdminProfileData? Profile { get; private set; }

    [BindProperty] public string? FirstName { get; set; } = "";
    [BindProperty] public string? LastName { get; set; } = "";
    [BindProperty] public string? Email { get; set; } = "";
    [BindProperty] public string? Phone { get; set; } = "";

    [BindProperty, DataType(DataType.Password)] public string? CurrentPassword { get; set; } = "";
    [BindProperty, DataType(DataType.Password)] public string? NewPassword { get; set; } = "";
    [BindProperty, DataType(DataType.Password)] public string? ConfirmPassword { get; set; } = "";

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        ModelState.Clear();
        var first = (FirstName ?? "").Trim();
        var last = (LastName ?? "").Trim();
        var email = (Email ?? "").Trim();
        var phone = (Phone ?? "").Trim();

        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last) || !email.Contains('@'))
        {
            ModelState.AddModelError(string.Empty, "Enter your first name, last name, and a valid email address.");
            await LoadProfileMetaOnlyAsync(cancellationToken);
            return Page();
        }
        if (first.Length > 50 || last.Length > 50 || email.Length > 255 || phone.Length > 20)
        {
            ModelState.AddModelError(string.Empty, "One or more contact fields exceed the maximum allowed length.");
            await LoadProfileMetaOnlyAsync(cancellationToken);
            return Page();
        }
        try
        {
            var saved = await Store.SaveProfileAsync(AdminId, first, last, email, phone, cancellationToken);
            if (!saved)
            {
                ModelState.AddModelError(string.Empty, "Email or phone number is already in use by another account.");
                await LoadProfileMetaOnlyAsync(cancellationToken);
                return Page();
            }

            HttpContext.Session.SetString("UserName", $"{first} {last}");
            TempData["Notice"] = "Contact details saved.";
            return RedirectToPage();
        }
        catch
        {
            ShowDatabaseError();
            await LoadProfileMetaOnlyAsync(cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostPasswordAsync(CancellationToken cancellationToken)
    {
        ModelState.Clear();
        var current = CurrentPassword ?? "";
        var next = NewPassword ?? "";
        var confirm = ConfirmPassword ?? "";

        if (string.IsNullOrWhiteSpace(current) || next.Length < 8 || next != confirm)
        {
            ModelState.AddModelError(string.Empty, "Check your current password and enter a matching new password (at least 8 characters).");
            await LoadAsync(cancellationToken);
            return Page();
        }
        try
        {
            if (await Store.ChangePasswordAsync(AdminId, current, next, cancellationToken))
            {
                TempData["Notice"] = "Password updated.";
                return RedirectToPage();
            }
            ModelState.AddModelError(string.Empty, "Current password is incorrect.");
        }
        catch
        {
            ShowDatabaseError();
        }
        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Profile = await Store.GetProfileAsync(AdminId, cancellationToken);
            if (Profile is null) { ShowDatabaseError(); return; }
            FirstName = Profile.FirstName;
            LastName = Profile.LastName;
            Email = Profile.Email;
            Phone = Profile.Phone;
        }
        catch { ShowDatabaseError(); }
    }

    private async Task LoadProfileMetaOnlyAsync(CancellationToken cancellationToken)
    {
        try { Profile = await Store.GetProfileAsync(AdminId, cancellationToken); }
        catch { ShowDatabaseError(); }
    }
}
