using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class CarModelsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public int? BrandFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? BodyFilter { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string? FuelFilter { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";

    [BindProperty] public int EditId { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public int BrandId { get; set; }
    [BindProperty] public string? ModelName { get; set; } = "";
    [BindProperty] public string? BodyType { get; set; } = "Sedan";
    [BindProperty] public string? FuelType { get; set; } = "Petrol";

    public List<AdminCarModelRow> Models { get; private set; } = [];
    public List<AdminOption> Brands { get; private set; } = [];
    public List<string> BodyTypes { get; private set; } = ["Sedan", "SUV", "Hatchback", "Pickup", "Coupe", "Van", "Wagon"];
    public List<string> FuelTypes { get; private set; } = ["Petrol", "Diesel", "Hybrid", "Electric"];
    public int TotalModels { get; private set; }

    public async Task OnGetAsync(int? edit, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (edit.HasValue)
        {
            var found = Models.FirstOrDefault(m => m.Id == edit.Value);
            if (found is not null)
            {
                IsEdit = true;
                EditId = found.Id;
                BrandId = found.BrandId;
                ModelName = found.Name;
                BodyType = found.BodyType;
                FuelType = found.FuelType;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var name = (ModelName ?? "").Trim();
        var body = (BodyType ?? "").Trim();
        var fuel = (FuelType ?? "").Trim();

        ModelState.Clear();
        if (BrandId <= 0 || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(body) || string.IsNullOrWhiteSpace(fuel))
            ModelState.AddModelError(string.Empty, "Brand, model name, body type, and fuel type are required.");
        else if (name.Length > 50 || body.Length > 30 || fuel.Length > 30)
            ModelState.AddModelError(string.Empty, "One or more fields exceed the allowed length.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            if (IsEdit)
            {
                await Store.UpdateCarModelAsync(EditId, BrandId, name, body, fuel, cancellationToken);
                TempData["Notice"] = $"Car model '{name}' updated.";
            }
            else
            {
                await Store.CreateCarModelAsync(AdminId, BrandId, name, body, fuel, cancellationToken);
                TempData["Notice"] = $"Car model '{name}' added.";
            }
            return RedirectToPage();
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

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        try
        {
            await Store.DeleteCarModelAsync(id, cancellationToken);
            TempData["Notice"] = "Car model deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not delete this car model.";
        }
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Brands = await Store.GetBrandOptionsAsync(cancellationToken);
            var all = await Store.GetCarModelsAsync(cancellationToken);
            TotalModels = all.Count;

            BodyTypes = BodyTypes.Union(all.Select(m => m.BodyType)).Distinct().OrderBy(x => x).ToList();
            FuelTypes = FuelTypes.Union(all.Select(m => m.FuelType)).Distinct().OrderBy(x => x).ToList();

            var bodyFilter = string.IsNullOrWhiteSpace(BodyFilter) ? "All" : BodyFilter;
            var fuelFilter = string.IsNullOrWhiteSpace(FuelFilter) ? "All" : FuelFilter;
            var q = (Search ?? "").Trim();
            Models = all
                .Where(m => !BrandFilter.HasValue || m.BrandId == BrandFilter.Value)
                .Where(m => bodyFilter == "All" || string.Equals(m.BodyType, bodyFilter, StringComparison.OrdinalIgnoreCase))
                .Where(m => fuelFilter == "All" || string.Equals(m.FuelType, fuelFilter, StringComparison.OrdinalIgnoreCase))
                .Where(m => string.IsNullOrEmpty(q)
                    || m.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || m.BrandName.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
