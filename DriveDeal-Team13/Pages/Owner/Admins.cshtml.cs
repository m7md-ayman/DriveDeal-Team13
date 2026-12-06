using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class AdminsModel(DatabaseStore store) : OwnerPageModel
{
    public IReadOnlyList<StaffMember> Admins { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try { Admins = await store.GetAdminsAsync(cancellationToken); }
        catch { SetDatabaseError(); }
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(int id, CancellationToken cancellationToken)
    {
        if (id == UserId)
        {
            TempData["Error"] = "You cannot suspend your own account.";
            return RedirectToPage();
        }
        try
        {
            if (!await store.ToggleAdminStatusAsync(id, UserId, cancellationToken)) TempData["Error"] = "That administrator status could not be changed.";
            else TempData["Notice"] = "Administrator status updated.";
            return RedirectToPage();
        }
        catch { SetDatabaseError(); await LoadAsync(cancellationToken); return Page(); }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try { Admins = await store.GetAdminsAsync(cancellationToken); }
        catch { SetDatabaseError(); }
    }
}
