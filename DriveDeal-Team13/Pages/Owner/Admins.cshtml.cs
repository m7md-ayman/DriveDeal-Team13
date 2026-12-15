using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class AdminsModel : OwnerPageModel
{
    private readonly DatabaseStore store;

    public AdminsModel(DatabaseStore databaseStore)
    {
        store = databaseStore;
    }

    public IReadOnlyList<StaffMember> Admins { get; private set; } = [];

    public void OnGet()
    {
        try { Admins = store.GetAdmins(); }
        catch { SetDatabaseError(); }
    }

    public IActionResult OnPostToggleStatus(int id)
    {
        if (id == UserId)
        {
            TempData["Error"] = "You cannot suspend your own account.";
            return RedirectToPage();
        }
        try
        {
            if (!store.ToggleAdminStatus(id, UserId)) TempData["Error"] = "That administrator status could not be changed.";
            else TempData["Notice"] = "Administrator status updated.";
            return RedirectToPage();
        }
        catch { SetDatabaseError(); Load(); return Page(); }
    }

    private void Load()
    {
        try { Admins = store.GetAdmins(); }
        catch { SetDatabaseError(); }
    }
}
