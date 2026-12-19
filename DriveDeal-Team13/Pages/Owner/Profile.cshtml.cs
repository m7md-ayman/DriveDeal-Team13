using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class ProfileModel : OwnerPageModel
{
    private readonly DatabaseStore store;

    public ProfileModel(DatabaseStore databaseStore)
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
    [EmailAddress]
    [StringLength(255)]
    public string Email { get; set; } = "";

    [BindProperty]
    [Phone]
    [StringLength(20)]
    public string Phone { get; set; } = "";

    public string AccountStatus { get; private set; } = "";

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostSave()
    {
        if (!ModelState.IsValid)
        {
            LoadStatus();
            return Page();
        }

        try
        {
            bool saved = store.UpdateProfile(UserId, FirstName.Trim(), LastName.Trim(), Email.Trim(), Phone);
            if (!saved)
            {
                ModelState.AddModelError(string.Empty, "That email address or phone number is already assigned to an account.");
                LoadStatus();
                return Page();
            }

            HttpContext.Session.SetString("UserName", FirstName.Trim() + " " + LastName.Trim());
            TempData["Notice"] = "Your profile details have been saved.";
            return RedirectToPage();
        }
        catch
        {
            SetDatabaseError();
            LoadStatus();
            return Page();
        }
    }

    private void Load()
    {
        try
        {
            var profile = store.GetProfile(UserId);
            if (profile == null)
            {
                SetDatabaseError();
                return;
            }

            FirstName = profile.Value.First;
            LastName = profile.Value.Last;
            Email = profile.Value.Email;
            if (profile.Value.Phone == null)
            {
                Phone = "";
            }
            else
            {
                Phone = profile.Value.Phone;
            }
            AccountStatus = profile.Value.Status;
        }
        catch
        {
            SetDatabaseError();
        }
    }

    private void LoadStatus()
    {
        try
        {
            var profile = store.GetProfile(UserId);
            if (profile == null)
            {
                AccountStatus = "";
            }
            else
            {
                AccountStatus = profile.Value.Status;
            }
        }
        catch
        {
            SetDatabaseError();
        }
    }
}