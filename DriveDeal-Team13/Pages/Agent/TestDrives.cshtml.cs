using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class TestDrivesModel : AgentPageModel
{
    public TestDrivesModel(IConfiguration configuration) : base(configuration)
    {
    }

    public List<AgentDrive> Drives { get; private set; } = new List<AgentDrive>();
    [BindProperty(SupportsGet = true)]
    public string Filter { get; set; } = "Pending";
    [BindProperty]
    public int DriveId { get; set; }
    [BindProperty]
    public string Decision { get; set; } = "";

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostDecide()
    {
        try
        {
            var changed = Store.SetDriveStatus(AgentId, DriveId, Decision);
            TempData[changed ? "Notice" : "Error"] = changed ? $"Test drive {Decision.ToLowerInvariant()}." : "Only pending requests assigned to you can be updated.";
        }
        catch
        {
            TempData["Error"] = "Could not update the request.";
        }
        return RedirectToPage();
    }

    private void Load()
    {
        try
        {
            Drives.Clear();
            foreach (AgentDrive item in Store.Drives(AgentId))
            {
                if (Filter == "All" || item.Status == Filter)
                {
                    Drives.Add(item);
                }
            }
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
