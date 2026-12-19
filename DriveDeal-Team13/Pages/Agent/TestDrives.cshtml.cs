using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class TestDrivesModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    public List<AgentDrive> Drives { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public string Filter { get; set; } = "Pending";
    [BindProperty] public int DriveId { get; set; }
    [BindProperty] public string Decision { get; set; } = "";

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostDecideAsync()
    {
        try
        {
            var changed = await Store.SetDriveStatusAsync(AgentId, DriveId, Decision);
            TempData[changed ? "Notice" : "Error"] = changed ? $"Test drive {Decision.ToLowerInvariant()}." : "Only pending requests assigned to you can be updated.";
        }
        catch { TempData["Error"] = "Could not update the request."; }
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        try { Drives = await Store.DrivesAsync(AgentId); }
        catch { ShowDatabaseError(); }
    }
}
