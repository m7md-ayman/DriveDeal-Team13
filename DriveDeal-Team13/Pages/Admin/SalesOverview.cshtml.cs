using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class SalesOverviewModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";
    [BindProperty(SupportsGet = true)] public int? AgentFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? PaymentType { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string? Status { get; set; } = "All";
    [BindProperty(SupportsGet = true), DataType(DataType.Date)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true), DataType(DataType.Date)] public DateTime? To { get; set; }

    public List<AdminSaleRow> Sales { get; private set; } = [];
    public Dictionary<int, List<AdminSalePaymentRow>> PaymentsBySale { get; private set; } = [];
    public List<AdminOption> Agents { get; private set; } = [];

    public decimal TotalValue => Sales.Sum(s => s.FinalPrice);
    public decimal TotalCollected => Sales.Sum(s => s.PaidAmount);
    public decimal TotalBalance => Sales.Sum(s => s.Balance);

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnGetExportAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
        var csv = new StringBuilder();
        csv.AppendLine("Sale_ID,Date,Vehicle,Chassis_Number,Customer,Sales_Agent,Final_Price,Payment_Type,Paid_Amount,Remaining_Balance,Status");
        foreach (var s in Sales)
        {
            csv.AppendLine(string.Join(",",
                s.Id,
                Csv(s.SaleDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                Csv(s.Vehicle),
                Csv(s.ChassisNumber),
                Csv(s.CustomerName),
                Csv(s.AgentName),
                s.FinalPrice.ToString("0.00", CultureInfo.InvariantCulture),
                Csv(s.PaymentType),
                s.PaidAmount.ToString("0.00", CultureInfo.InvariantCulture),
                s.Balance.ToString("0.00", CultureInfo.InvariantCulture),
                Csv(s.Status)));
        }
        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", "drivedeal-admin-sales.csv");
    }

    private static string Csv(string value) => $"\"{value.Replace("\"", "\"\"")}\"";

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            Agents = await Store.GetAllAgentOptionsAsync(cancellationToken);
            var (allSales, payments) = await Store.GetSalesOverviewAsync(cancellationToken);
            PaymentsBySale = payments;

            var paymentType = string.IsNullOrWhiteSpace(PaymentType) ? "All" : PaymentType;
            var status = string.IsNullOrWhiteSpace(Status) ? "All" : Status;
            var q = (Search ?? "").Trim();
            Sales = allSales
                .Where(s => !AgentFilter.HasValue || s.AgentId == AgentFilter.Value)
                .Where(s => paymentType == "All" || s.PaymentType == paymentType)
                .Where(s => status == "All" || s.Status == status)
                .Where(s => !From.HasValue || s.SaleDate.Date >= From.Value.Date)
                .Where(s => !To.HasValue || s.SaleDate.Date <= To.Value.Date)
                .Where(s => string.IsNullOrEmpty(q)
                    || s.Vehicle.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || s.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || s.AgentName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || s.ChassisNumber.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
