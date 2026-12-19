using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class BrandsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";
    [BindProperty] public int EditId { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public string? BrandName { get; set; } = "";

    public List<AdminBrandRow> Brands { get; private set; } = [];
    public int TotalBrands { get; private set; }
    public int TotalModels { get; private set; }
    public int TotalCars { get; private set; }

    public async Task OnGetAsync(int? edit, CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        if (edit.HasValue)
        {
            var found = Brands.FirstOrDefault(b => b.Id == edit.Value);
            if (found is not null)
            {
                IsEdit = true;
                EditId = found.Id;
                BrandName = found.Name;
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        var name = (BrandName ?? "").Trim();
        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(name) || name.Length > 50)
        {
            ModelState.AddModelError(string.Empty, "Enter a brand name (up to 50 characters).");
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            if (IsEdit)
            {
                await Store.UpdateBrandAsync(EditId, name, cancellationToken);
                TempData["Notice"] = $"Brand renamed to '{name}'.";
            }
            else
            {
                await Store.CreateBrandAsync(AdminId, name, cancellationToken);
                TempData["Notice"] = $"Brand '{name}' added.";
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
            await Store.DeleteBrandAsync(id, cancellationToken);
            TempData["Notice"] = "Brand deleted.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not delete this brand.";
        }
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var all = await Store.GetBrandsAsync(cancellationToken);
            TotalBrands = all.Count;
            TotalModels = all.Sum(b => b.ModelCount);
            TotalCars = all.Sum(b => b.CarCount);
            var q = (Search ?? "").Trim();
            Brands = string.IsNullOrEmpty(q)
                ? all
                : all.Where(b => b.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
