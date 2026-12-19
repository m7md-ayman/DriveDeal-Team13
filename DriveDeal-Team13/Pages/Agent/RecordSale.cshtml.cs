using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class RecordSaleModel : AgentPageModel
{
    public RecordSaleModel(IConfiguration configuration) : base(configuration)
    {
    }

    [BindProperty]
    public int CustomerId { get; set; }
    [BindProperty]
    public int CarId { get; set; }
    [BindProperty]
    public decimal FinalPrice { get; set; }
    [BindProperty]
    public string PaymentType { get; set; } = "Installment";
    [BindProperty]
    public int Installments { get; set; } = 12;
    [BindProperty]
    public decimal DownPayment { get; set; }
    [BindProperty]
    public DateTime? FirstDueDate { get; set; }
    public List<AgentChoice> Customers { get; private set; } = new List<AgentChoice>();
    public List<AgentChoice> Cars { get; private set; } = new List<AgentChoice>();
    public bool PreviewReady { get; private set; }
    public string PreviewCustomer => Customers.FirstOrDefault(c => c.Id == CustomerId)?.Label ?? "Not selected";
    public string PreviewCar => Cars.FirstOrDefault(c => c.Id == CarId)?.Label ?? "Not selected";
    public decimal PreviewMonthly => PaymentType == "Installment" && Installments > 0
    ? Math.Max(0, (FinalPrice - DownPayment) / Installments) : 0;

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
            Store.RecordSale(AgentId, CustomerId, CarId, FinalPrice, PaymentType, DownPayment, Installments, FirstDueDate);
            TempData["Notice"] = "Sale recorded successfully.";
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
            Customers = Store.Customers(AgentId);
            Cars = Store.Cars(AgentId);
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
