using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class SalesAgentsModel(DatabaseStore store) : OwnerPageModel
{
    public IReadOnlyList<StaffMember> Agents { get; private set; } = [];
    public int ActiveCount => Agents.Count(a => a.Status == "Active");
    public int SuspendedCount => Agents.Count(a => a.Status == "Suspended");
    public StaffMember? TopAgent => Agents.OrderByDescending(a => int.TryParse(a.Scope?.Split(' ')[0], out var count) ? count : 0).FirstOrDefault();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try { Agents = await store.GetAgentsAsync(cancellationToken); }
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
            if (!await store.ToggleAgentStatusAsync(id, UserId, cancellationToken)) TempData["Error"] = "That sales agent status could not be changed.";
            else TempData["Notice"] = "Sales agent status updated.";
            return RedirectToPage();
        }
        catch { SetDatabaseError(); await LoadAsync(cancellationToken); return Page(); }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try { Agents = await store.GetAgentsAsync(cancellationToken); }
        catch { SetDatabaseError(); }
    }
}
