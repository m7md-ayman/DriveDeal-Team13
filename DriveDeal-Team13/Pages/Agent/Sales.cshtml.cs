using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class SalesModel : AgentPageModel
{
    public SalesModel(IConfiguration configuration) : base(configuration)
    {
    }

    public List<AgentSale> Sales { get; private set; } = new List<AgentSale>();
    [BindProperty(SupportsGet = true)]
    public string Search { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string PaymentType { get; set; } = "All";
    [BindProperty(SupportsGet = true)]
    public string Status { get; set; } = "All";
    [BindProperty(SupportsGet = true)]
    public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)]
    public DateTime? To { get; set; }

    public void OnGet()
    {
        try
        {
            foreach (AgentSale sale in Store.Sales(AgentId))
            {
                if (!string.IsNullOrWhiteSpace(Search)
                && !sale.Customer.Contains(Search, StringComparison.OrdinalIgnoreCase)
                && !sale.Car.Contains(Search, StringComparison.OrdinalIgnoreCase)
                && sale.Id.ToString() != Search.Trim())
                {
                    continue;
                }
                if (PaymentType != "All" && sale.PaymentType != PaymentType)
                {
                    continue;
                }
                if (Status != "All" && sale.Status != Status)
                {
                    continue;
                }
                if (From.HasValue && sale.Date.Date < From.Value.Date)
                {
                    continue;
                }
                if (To.HasValue && sale.Date.Date > To.Value.Date)
                {
                    continue;
                }
                Sales.Add(sale);
            }
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
