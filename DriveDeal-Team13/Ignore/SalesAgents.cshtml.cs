using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class SalesAgentsModel : OwnerPageModel
{
    private readonly DatabaseStore store;

    public SalesAgentsModel(DatabaseStore databaseStore)
    {
        store = databaseStore;
    }

    public IReadOnlyList<StaffMember> Agents { get; private set; } = [];
    public int ActiveCount => Agents.Count(a => a.Status == "Active");
    public int SuspendedCount => Agents.Count(a => a.Status == "Suspended");
    public StaffMember? TopAgent => Agents.OrderByDescending(a => int.TryParse(a.Scope?.Split(' ')[0], out var count) ? count : 0).FirstOrDefault();

    public void OnGet()
    {
        try { Agents = store.GetAgents(); }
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
            if (!store.ToggleAgentStatus(id, UserId)) TempData["Error"] = "That sales agent status could not be changed.";
            else TempData["Notice"] = "Sales agent status updated.";
            return RedirectToPage();
        }
        catch { SetDatabaseError(); Load(); return Page(); }
    }

    private void Load()
    {
        try { Agents = store.GetAgents(); }
        catch { SetDatabaseError(); }
    }
}
