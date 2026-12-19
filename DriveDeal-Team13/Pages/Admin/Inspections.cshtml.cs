using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class InspectionsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public int? CarId { get; set; }

    [BindProperty] public int EditItemNumber { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public string? PartChecked { get; set; } = "";
    [BindProperty] public string? ItemCondition { get; set; } = "Good";
    [BindProperty] public string? Notes { get; set; } = "";

    public List<AdminCarRow> Cars { get; private set; } = [];
    public AdminCarRow? SelectedCar { get; private set; }
    public List<AdminInspectionItemRow> Items { get; private set; } = [];

    public static readonly string[] CommonParts =
        ["Engine", "Brakes", "Tires", "Interior", "Body", "Transmission", "Suspension", "Battery", "Air Conditioning", "Electrical"];

    public async Task OnGetAsync(int? editItem, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (editItem.HasValue)
        {
            var found = Items.FirstOrDefault(x => x.ItemNumber == editItem.Value);
            if (found is not null)
            {
                IsEdit = true;
                EditItemNumber = found.ItemNumber;
                PartChecked = found.PartChecked;
                ItemCondition = found.ItemCondition;
                Notes = found.Notes;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (!CarId.HasValue || CarId.Value <= 0)
        {
            TempData["Error"] = "Please select a vehicle first.";
            return RedirectToPage();
        }

        var part = (PartChecked ?? "").Trim();
        var condition = string.IsNullOrWhiteSpace(ItemCondition) ? "Good" : ItemCondition.Trim();
        var notes = (Notes ?? "").Trim();
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(part) || part.Length > 50)
        {
            ModelState.AddModelError(string.Empty, "Enter the part checked (up to 50 characters).");
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            if (IsEdit)
            {
                await Store.UpdateInspectionItemAsync(AdminId, CarId.Value, EditItemNumber, part, condition, notes, cancellationToken);
                TempData["Notice"] = $"Inspection item #{EditItemNumber} updated.";
            }
            else
            {
                await Store.AddInspectionItemAsync(AdminId, CarId.Value, part, condition, notes, cancellationToken);
                TempData["Notice"] = $"Inspection item for '{part}' added.";
            }
            return RedirectToPage(new { carId = CarId.Value });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadAsync(cancellationToken);
            return Page();
        }
        catch
        {
            ShowDatabaseError();
            await LoadAsync(cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostDeleteAsync(int carId, int itemNumber, CancellationToken cancellationToken)
    {
        try
        {
            await Store.DeleteInspectionItemAsync(carId, itemNumber, cancellationToken);
            TempData["Notice"] = $"Inspection item #{itemNumber} removed.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not remove inspection item.";
        }
        return RedirectToPage(new { carId });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Cars = await Store.GetCarsAsync(cancellationToken);
            if (!CarId.HasValue && Cars.Count > 0)
                CarId = Cars[0].Id;

            SelectedCar = CarId.HasValue ? Cars.FirstOrDefault(c => c.Id == CarId.Value) : null;
            if (SelectedCar is not null)
                Items = await Store.GetInspectionItemsAsync(SelectedCar.Id, cancellationToken);
        }
        catch { ShowDatabaseError(); }
    }
}
