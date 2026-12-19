using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class RecordPaymentModel : AgentPageModel
{
    public RecordPaymentModel(IConfiguration configuration) : base(configuration)
    {
    }

    [BindProperty]
    public int SaleId { get; set; }
    [BindProperty]
    public int PendingId { get; set; }
    [BindProperty]
    public decimal Amount { get; set; }
    [BindProperty]
    public DateTime PaymentDate { get; set; } = DateTime.Today;
    [BindProperty]
    public string PaymentPurpose { get; set; } = "Installment";
    public List<AgentSale> Sales { get; private set; } = new List<AgentSale>();
    public List<AgentDue> PendingPayments { get; private set; } = new List<AgentDue>();
    public List<AgentSale> OutstandingSales { get; private set; } = new List<AgentSale>();
    public bool PreviewReady { get; private set; }
    public AgentSale? SelectedSale => Sales.FirstOrDefault(s => s.Id == SaleId);

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostPreview()
    {
        Load();
        PreviewReady = true;
        return Page();
    }

    public IActionResult OnPostSave()
    {
        if (!ModelState.IsValid)
        {
            Load();
            return Page();
        }
        try
        {
            Store.RecordPayment(AgentId, SaleId, PendingId, Amount, PaymentPurpose, PaymentDate);
            TempData["Notice"] = "Payment recorded successfully.";
            return RedirectToPage("/Agent/Sales");
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }
        catch
        {
            ShowDatabaseError();
        }
        Load();
        return Page();
    }

    private void Load()
    {
        try
        {
            Sales.Clear();
            OutstandingSales.Clear();
            foreach (AgentSale sale in Store.Sales(AgentId))
            {
                if (sale.Status != "Reserved")
                {
                    Sales.Add(sale);
                    if (sale.Balance > 0 && OutstandingSales.Count < 8)
                    {
                        OutstandingSales.Add(sale);
                    }
                }
            }
            PendingPayments = Store.Dues(AgentId);
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
