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

    public SalesRevenueModel(DatabaseStore databaseStore, ILogger<SalesRevenueModel> log, IWebHostEnvironment webEnvironment, IConfiguration configuration) : base(configuration)
    {
        store = databaseStore;
        logger = log;
        environment = webEnvironment;
    }

    [BindProperty(SupportsGet = true)]
    public string Period { get; set; } = "All periods";

    [BindProperty(SupportsGet = true)]
    public string Agent { get; set; } = "All agents";

    [BindProperty(SupportsGet = true)]
    public string Status { get; set; } = "";

    [BindProperty(SupportsGet = true)]
    public string PaymentType { get; set; } = "All payment types";

    [BindProperty(SupportsGet = true)]
    public int? PaymentSaleId { get; set; }

    public string ChartData { get; private set; } = "{}";
    public IReadOnlyList<SaleRow> Sales { get; private set; } = new List<SaleRow>();
    public List<OwnerPaymentSale> PaymentDrawerSales { get; private set; } = new List<OwnerPaymentSale>();
    public IReadOnlyList<AgentOption> Agents { get; private set; } = new List<AgentOption>();
    public IReadOnlyList<RecordOption> SaleStatuses { get; private set; } = new List<RecordOption>();
    public int InstallmentSales { get; private set; }
    public decimal CollectedThisMonth { get; private set; }

    public decimal Total { get; private set; }
    public int CashSales { get; private set; }

    public IReadOnlyList<string> PaymentTypes { get; } = new List<string> { "Cash", "Installment" };
    public string? DebugException { get; private set; }

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnGetExport()
    {
        try
        {
            SalesReportData data = store.GetSalesReport(Period, ParseAgent(), PaymentType, Status);
            var csv = new StringBuilder("Date,Vehicle,Customer,Agent,Final price,Payment type,Remaining balance,Status\r\n");
            foreach (SaleRow row in data.Sales)
            {
                csv.AppendLine($"\"{Csv(row.Date)}\",\"{Csv(row.Car)}\",\"{Csv(row.Customer)}\",\"{Csv(row.Agent)}\",{row.Price.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"{Csv(row.PaymentType)}\",{row.Balance.ToString(System.Globalization.CultureInfo.InvariantCulture)},\"{Csv(row.Status)}\"");
            }

            byte[] csvBytes = Encoding.UTF8.GetBytes(csv.ToString());
            byte[] preamble = Encoding.UTF8.GetPreamble();
            byte[] fileContents = new byte[preamble.Length + csvBytes.Length];
            Buffer.BlockCopy(preamble, 0, fileContents, 0, preamble.Length);
            Buffer.BlockCopy(csvBytes, 0, fileContents, preamble.Length, csvBytes.Length);
            return File(fileContents, "text/csv", "drivedeal-sales.csv");
        }
        catch (Exception exception)
        {
            ReportError(exception);
            Load();
            return Page();
        }
    }

    private int? ParseAgent()
    {
        int agentId;
        if (int.TryParse(Agent, out agentId))
        {
            return agentId;
        }

        return null;
    }

    private static string Csv(string value)
    {
        return value.Replace("\"", "\"\"");
    }

    private void Load()
    {
        bool validPeriod = Period == "All periods" || Period == "Last 30 days" || Period == "Last 90 days" || Period == "Year to date";
        if (!validPeriod)
        {
            Period = "All periods";
        }

        SaleStatuses = store.GetRecordOptions("SaleStatus");
        bool validStatus = string.IsNullOrWhiteSpace(Status);
        foreach (RecordOption option in SaleStatuses) if (option.Value == Status) validStatus = true;
        if (!validStatus) Status = "";

        bool validPaymentType = PaymentType == "All payment types" || PaymentType == "Cash" || PaymentType == "Installment";
        if (!validPaymentType)
        {
            PaymentType = "All payment types";
        }

        try
        {
            SalesReportData data = store.GetSalesReport(Period, ParseAgent(), PaymentType, Status);
            Sales = data.Sales;
            Total = data.Total;
            CashSales = 0;
            foreach (SaleRow sale in Sales)
            {
                if (sale.Status == "Completed" && sale.PaymentType == "Cash") CashSales++;
            }
            List<int> saleIds = new List<int>();
            foreach (SaleRow sale in Sales) saleIds.Add(sale.Id);
            PaymentDrawerSales = LoadPaymentDrawerData(saleIds);
            Agents = data.Agents;
            InstallmentSales = data.InstallmentSales;
            CollectedThisMonth = data.CollectedThisMonth;
            ChartData = data.ChartData;
        }
        catch (Exception exception)
        {
            ReportError(exception);
        }
    }

    private void ReportError(Exception exception)
    {
        logger.LogError(exception, "Failed to load or export the Sales & revenue report from Test.");
        if (environment.IsDevelopment())
        {
            DebugException = exception.ToString();
        }

        SetDatabaseError();
    }
}
