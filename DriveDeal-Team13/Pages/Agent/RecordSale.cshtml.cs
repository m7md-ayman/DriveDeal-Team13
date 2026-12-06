using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class RecordSaleModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    [BindProperty] public int CustomerId { get; set; }
    [BindProperty] public int CarId { get; set; }
    [BindProperty] public decimal FinalPrice { get; set; }
    [BindProperty] public string PaymentType { get; set; } = "Installment";
    [BindProperty] public int Installments { get; set; } = 12;
    [BindProperty] public decimal DownPayment { get; set; }
    [BindProperty] public DateTime? FirstDueDate { get; set; }
    public List<AgentChoice> Customers { get; private set; } = [];
    public List<AgentChoice> Cars { get; private set; } = [];
    public bool PreviewReady { get; private set; }
    public string PreviewCustomer => Customers.FirstOrDefault(c => c.Id == CustomerId)?.Label ?? "Not selected";
    public string PreviewCar => Cars.FirstOrDefault(c => c.Id == CarId)?.Label ?? "Not selected";
    public decimal PreviewMonthly => PaymentType == "Installment" && Installments > 0
        ? Math.Max(0, (FinalPrice - DownPayment) / Installments) : 0;


    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostPreviewAsync()
    {
        await LoadAsync();
        PreviewReady = true;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        try
        {
            await Store.RecordSaleAsync(AgentId, CustomerId, CarId, FinalPrice, PaymentType, DownPayment, Installments, FirstDueDate);
            TempData["Notice"] = "Sale recorded successfully.";
            return RedirectToPage("/Agent/Sales");
        }
        catch (InvalidOperationException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        catch { ShowDatabaseError(); }
        await LoadAsync(); return Page();
    }

    private async Task LoadAsync()
    {
        try { Customers = await Store.CustomersAsync(AgentId); Cars = await Store.CarsAsync(AgentId); }
        catch { ShowDatabaseError(); }
    }
}
