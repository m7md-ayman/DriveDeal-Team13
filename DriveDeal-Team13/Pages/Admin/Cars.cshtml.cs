using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class CarsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public int? BrandFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";

    [BindProperty] public int EditId { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public int ModelId { get; set; }
    [BindProperty] public string? ChassisNumber { get; set; } = "";
    [BindProperty] public string? PlateNumber { get; set; } = "";
    [BindProperty] public int ManufacturingYear { get; set; } = DateTime.Today.Year;
    [BindProperty] public string? Transmission { get; set; } = "Automatic";
    [BindProperty] public string? CarStatus { get; set; } = "Available";
    [BindProperty] public string? Color { get; set; } = "";
    [BindProperty] public decimal AskingPrice { get; set; }
    [BindProperty] public int Mileage { get; set; }

    public List<AdminCarRow> Cars { get; private set; } = [];
    public List<AdminOption> Brands { get; private set; } = [];
    public List<AdminOption> ModelOptions { get; private set; } = [];

    public int AvailableCount { get; private set; }
    public int ReservedCount { get; private set; }
    public int SoldCount { get; private set; }
    public decimal AvailableValue { get; private set; }

    public async Task OnGetAsync(int? edit, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (edit.HasValue)
        {
            var car = Cars.FirstOrDefault(c => c.Id == edit.Value);
            if (car is not null)
            {
                IsEdit = true;
                EditId = car.Id;
                ModelId = car.ModelId;
                ChassisNumber = car.ChassisNumber;
                PlateNumber = car.PlateNumber;
                ManufacturingYear = car.ManufacturingYear;
                Transmission = car.Transmission;
                CarStatus = car.Status;
                Color = car.Color;
                AskingPrice = car.AskingPrice;
                Mileage = car.Mileage;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var chassis = (ChassisNumber ?? "").Trim().ToUpperInvariant();
        var plate = (PlateNumber ?? "").Trim().ToUpperInvariant();
        var color = (Color ?? "").Trim();
        var trans = string.IsNullOrWhiteSpace(Transmission) ? "Automatic" : Transmission.Trim();
        var carStatus = string.IsNullOrWhiteSpace(CarStatus) ? "Available" : CarStatus.Trim();

        ModelState.Clear();
        if (ModelId <= 0)
            ModelState.AddModelError(string.Empty, "Please select a car model.");
        if (string.IsNullOrWhiteSpace(chassis) || chassis.Length > 17)
            ModelState.AddModelError(string.Empty, "Chassis number is required (up to 17 characters).");
        if (plate.Length > 15)
            ModelState.AddModelError(string.Empty, "Plate number cannot exceed 15 characters.");
        if (ManufacturingYear < 1950 || ManufacturingYear > DateTime.Today.Year + 1)
            ModelState.AddModelError(string.Empty, $"Manufacturing year must be between 1950 and {DateTime.Today.Year + 1}.");
        if (string.IsNullOrWhiteSpace(color) || color.Length > 30)
            ModelState.AddModelError(string.Empty, "Color is required (up to 30 characters).");
        if (AskingPrice <= 0)
            ModelState.AddModelError(string.Empty, "Asking price must be greater than zero.");
        if (Mileage < 0)
            ModelState.AddModelError(string.Empty, "Mileage cannot be negative.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            if (IsEdit)
            {
                await Store.UpdateCarAsync(EditId, ModelId, chassis, plate, ManufacturingYear, trans, carStatus, color, AskingPrice, Mileage, cancellationToken);
                TempData["Notice"] = $"Vehicle #{EditId} updated.";
            }
            else
            {
                await Store.CreateCarAsync(AdminId, ModelId, chassis, plate, ManufacturingYear, trans, color, AskingPrice, Mileage, cancellationToken);
                TempData["Notice"] = "Vehicle added to inventory as Available.";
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
            await Store.DeleteCarAsync(id, cancellationToken);
            TempData["Notice"] = $"Vehicle #{id} and its inspection checklist were removed.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not delete this vehicle.";
        }
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Brands = await Store.GetBrandOptionsAsync(cancellationToken);
            ModelOptions = await Store.GetModelOptionsAsync(cancellationToken);
            var all = await Store.GetCarsAsync(cancellationToken);

            AvailableCount = all.Count(c => c.Status == "Available");
            ReservedCount = all.Count(c => c.Status == "Reserved");
            SoldCount = all.Count(c => c.Status == "Sold");
            AvailableValue = all.Where(c => c.Status == "Available").Sum(c => c.AskingPrice);

            var statusFilter = string.IsNullOrWhiteSpace(Status) ? "All" : Status;
            var q = (Search ?? "").Trim();
            Cars = all
                .Where(c => statusFilter == "All" || c.Status == statusFilter)
                .Where(c => !BrandFilter.HasValue || c.BrandId == BrandFilter.Value)
                .Where(c => string.IsNullOrEmpty(q)
                    || c.DisplayTitle.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.ChassisNumber.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.PlateNumber.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.Color.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
