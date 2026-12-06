using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class ProfileModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    [BindProperty] public string FirstName { get; set; } = "";
    [BindProperty] public string LastName { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public string Phone { get; set; } = "";
    [BindProperty] public string CurrentPassword { get; set; } = "";
    [BindProperty] public string NewPassword { get; set; } = "";
    [BindProperty] public string ConfirmPassword { get; set; } = "";

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName) || !Email.Contains('@'))
        {
            ModelState.AddModelError(string.Empty,"Enter your name and a valid email address."); return Page();
        }
        if (FirstName.Length>50 || LastName.Length>50 || Email.Length>255 || Phone.Length>20)
        {
            ModelState.AddModelError(string.Empty,"Some contact information is too long."); return Page();
        }
        try
        {
            if (!await Store.SaveAgentProfileAsync(AgentId,FirstName.Trim(),LastName.Trim(),Email.Trim(),Phone.Trim()))
            { ModelState.AddModelError(string.Empty,"Email or phone is already in use."); return Page(); }
            HttpContext.Session.SetString("UserName",$"{FirstName.Trim()} {LastName.Trim()}");
            TempData["Notice"]="Contact details saved.";return RedirectToPage();
        }
        catch { ShowDatabaseError(); return Page(); }
    }

    public async Task<IActionResult> OnPostPasswordAsync()
    {
        if (string.IsNullOrWhiteSpace(CurrentPassword) || NewPassword.Length<8 || NewPassword!=ConfirmPassword)
            ModelState.AddModelError(string.Empty,"Check your old password and enter a matching new password (at least 8 characters).");
        else
        {
            try
            {
                if (await Store.ChangePasswordAsync(AgentId,CurrentPassword,NewPassword))
                { TempData["Notice"]="Password updated.";return RedirectToPage(); }
                ModelState.AddModelError(string.Empty,"Current password is incorrect.");
            }
            catch { ShowDatabaseError(); }
        }
        await LoadAsync(); return Page();
    }

    private async Task LoadAsync()
    {
        try
        {
            var profile=await Store.GetAgentProfileAsync(AgentId);
            if (profile is null) { ShowDatabaseError();return; }
            FirstName=profile.Value.First;LastName=profile.Value.Last;Email=profile.Value.Email;Phone=profile.Value.Phone;
        }
        catch { ShowDatabaseError(); }
    }
}
