using System.Text;
using System.Text.Json;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class SalesRevenueModel : OwnerPageModel
{
    private readonly DatabaseStore store;
    private readonly ILogger<SalesRevenueModel> logger;
    private readonly IWebHostEnvironment environment;

    public SalesRevenueModel(DatabaseStore databaseStore, ILogger<SalesRevenueModel> log, IWebHostEnvironment webEnvironment)
    {
        store = databaseStore;
        logger = log;
        environment = webEnvironment;
    }

    [BindProperty(SupportsGet = true)] public string Period { get; set; } = "All periods";
    [BindProperty(SupportsGet = true)] public string Agent { get; set; } = "All agents";
    [BindProperty(SupportsGet = true)] public string PaymentType { get; set; } = "All payment types";
    public string ChartData { get; private set; } = "{}";
    public IReadOnlyList<SaleRow> Sales { get; private set; } = [];
    public IReadOnlyList<AgentOption> Agents { get; private set; } = [];
    public int InstallmentSales { get; private set; }
    public decimal CollectedThisMonth { get; private set; }
    public decimal Total => Sales.Sum(s => s.Price);
    public IReadOnlyList<string> PaymentTypes { get; } = ["Cash", "Installment"];
    public string? DebugException { get; private set; }

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnGetExport()
    {
        try
        {
            var data = store.GetSalesReport(Period, ParseAgent(), PaymentType);
            var csv = new StringBuilder("Date,Vehicle,Customer,Agent,Final price,Payment type,Remaining balance,Status\r\n");
            foreach (var row in data.Sales)
                csv.AppendLine($"\"{Csv(row.Date)}\",\"{Csv(row.Car)}\",\"{Csv(row.Customer)}\",\"{Csv(row.Agent)}\",{row.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"{Csv(row.PaymentType)}\",{row.Balance.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"{Csv(row.Status)}\"");
            return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(), "text/csv", "drivedeal-sales.csv");
        }
        catch (Exception ex) { ReportError(ex); Load(); return Page(); }
    }

    private int? ParseAgent() => int.TryParse(Agent, out var id) ? id : null;
    private static string Csv(string value)
    {
        return value.Replace("\"", "\"\"");
    }

    private void Load()
    {
        if (Period is not ("All periods" or "Last 30 days" or "Last 90 days" or "Year to date")) Period = "All periods";
        if (PaymentType is not ("All payment types" or "Cash" or "Installment")) PaymentType = "All payment types";
        try
        {
            var data = store.GetSalesReport(Period, ParseAgent(), PaymentType);
            Sales = data.Sales; Agents = data.Agents; InstallmentSales = data.InstallmentSales; CollectedThisMonth = data.CollectedThisMonth; ChartData = data.ChartData;
        }
        catch (Exception ex) { ReportError(ex); }
    }

    private void ReportError(Exception exception)
    {
        logger.LogError(exception, "Failed to load or export the Sales & revenue report from Test.");
        if (environment.IsDevelopment()) DebugException = exception.ToString();
        SetDatabaseError();
    }
}
