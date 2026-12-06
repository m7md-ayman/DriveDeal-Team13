using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class ProfileModel(DatabaseStore store) : OwnerPageModel
{
    [BindProperty, Required, StringLength(50)] public string FirstName { get; set; } = "";
    [BindProperty, Required, StringLength(50)] public string LastName { get; set; } = "";
    [BindProperty, Required, EmailAddress, StringLength(255)] public string Email { get; set; } = "";
    [BindProperty, Phone, StringLength(20)] public string Phone { get; set; } = "";
    public string AccountStatus { get; private set; } = "";

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) { await LoadStatusAsync(cancellationToken); return Page(); }
        try
        {
            if (!await store.UpdateProfileAsync(UserId, FirstName.Trim(), LastName.Trim(), Email.Trim(), Phone, cancellationToken))
            {
                ModelState.AddModelError(string.Empty, "That email address or phone number is already assigned to an account.");
                await LoadStatusAsync(cancellationToken); return Page();
            }
            HttpContext.Session.SetString("UserName", $"{FirstName.Trim()} {LastName.Trim()}");
            TempData["Notice"] = "Your profile details have been saved.";
            return RedirectToPage();
        }
        catch { SetDatabaseError(); await LoadStatusAsync(cancellationToken); return Page(); }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var profile = await store.GetProfileAsync(UserId, cancellationToken);
            if (profile is null) { SetDatabaseError(); return; }
            FirstName = profile.Value.First; LastName = profile.Value.Last; Email = profile.Value.Email;
            Phone = profile.Value.Phone ?? ""; AccountStatus = profile.Value.Status;
        }
        catch { SetDatabaseError(); }
    }

    private async Task LoadStatusAsync(CancellationToken cancellationToken)
    {
        try { var profile = await store.GetProfileAsync(UserId, cancellationToken); AccountStatus = profile?.Status ?? ""; }
        catch { SetDatabaseError(); }
    }
}
