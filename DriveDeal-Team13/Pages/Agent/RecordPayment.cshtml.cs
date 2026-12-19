using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class RecordPaymentModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    [BindProperty] public int SaleId { get; set; }
    [BindProperty] public int PendingId { get; set; }
    [BindProperty] public decimal Amount { get; set; }
    [BindProperty] public DateTime PaymentDate { get; set; } = DateTime.Today;
    [BindProperty] public string PaymentPurpose { get; set; } = "Installment";
    public List<AgentSale> Sales { get; private set; } = [];
    public List<AgentDue> PendingPayments { get; private set; } = [];
    public bool PreviewReady { get; private set; }
    public AgentSale? SelectedSale => Sales.FirstOrDefault(s => s.Id == SaleId);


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
            await Store.RecordPaymentAsync(AgentId, SaleId, PendingId, Amount, PaymentPurpose, PaymentDate);
            TempData["Notice"] = "Payment recorded successfully.";
            return RedirectToPage("/Agent/Sales");
        }
        catch (InvalidOperationException ex) { ModelState.AddModelError(string.Empty, ex.Message); }
        catch { ShowDatabaseError(); }
        await LoadAsync(); return Page();
    }

    private async Task LoadAsync()
    {
        try
        {
            Sales = (await Store.SalesAsync(AgentId)).Where(s => s.Status != "Reserved").ToList();
            PendingPayments = await Store.DuesAsync(AgentId);
        }
        catch { ShowDatabaseError(); }
    }
}
