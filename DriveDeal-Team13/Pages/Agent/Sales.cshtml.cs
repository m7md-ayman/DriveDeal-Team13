using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class SalesModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    public List<AgentSale> Sales { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public string Search { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string PaymentType { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string Status { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            Sales = await Store.SalesAsync(AgentId);
            if (!string.IsNullOrWhiteSpace(Search)) Sales = Sales.Where(s => s.Customer.Contains(Search, StringComparison.OrdinalIgnoreCase) || s.Car.Contains(Search, StringComparison.OrdinalIgnoreCase) || s.Id.ToString()==Search.Trim()).ToList();
            if (PaymentType != "All") Sales = Sales.Where(s => s.PaymentType == PaymentType).ToList();
            if (Status != "All") Sales = Sales.Where(s => s.Status == Status).ToList();
            if (From.HasValue) Sales = Sales.Where(s => s.Date.Date >= From.Value.Date).ToList();
            if (To.HasValue) Sales = Sales.Where(s => s.Date.Date <= To.Value.Date).ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
