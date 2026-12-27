using System.Text.Json;
using DriveDeal_Team13.Models;

namespace DriveDeal_Team13.Pages.Owner;

public sealed class DashboardModel : OwnerPageModel
{
    private readonly DatabaseStore store;

    public DashboardModel(DatabaseStore databaseStore, IConfiguration configuration) : base(configuration)
    {
        store = databaseStore;
    }

    public string ChartData { get; private set; } = "{}";
    public string BottomChartData { get; private set; } = "{}";
    public IReadOnlyList<SaleRow> RecentSales { get; private set; } = new List<SaleRow>();
    public List<OwnerPaymentSale> PaymentDrawerSales { get; private set; } = new List<OwnerPaymentSale>();
    public decimal Collected { get; private set; }
    public decimal CollectionRate { get; private set; }
    public int StaffCount { get; private set; }
    public decimal Revenue { get; private set; }
    public int CarsSold { get; private set; }
    public int Reservations { get; private set; }
    public decimal Outstanding { get; private set; }
    public int SuspendedStaff { get; private set; }
    public int OverduePayments { get; private set; }
    public int ExpiringReservations { get; private set; }
    public int InventoryCount { get; private set; }
    public IReadOnlyDictionary<string, int> Inventory { get; private set; } = new Dictionary<string, int>();

    public void OnGet()
    {
        try
        {
            DashboardData data = store.GetDashboard();
            ChartData = data.ChartData;
            RecentSales = data.RecentSales;
            StaffCount = data.StaffCount;
            Revenue = data.Revenue;
            CarsSold = data.CarsSold;
            Reservations = data.Reservations;
            Outstanding = data.Outstanding;
            SuspendedStaff = data.SuspendedStaff;
            OverduePayments = data.OverduePayments;
            ExpiringReservations = data.ExpiringReservations;
            InventoryCount = data.InventoryCount;
            Inventory = data.Inventory;
            List<int> saleIds = new List<int>();
            foreach (SaleRow sale in RecentSales) saleIds.Add(sale.Id);
            PaymentDrawerSales = LoadPaymentDrawerData(saleIds);
            LoadBottomCharts();
        }
        catch
        {
            SetDatabaseError();
        }
    }

    private void LoadBottomCharts()
    {
        Collected = store.GetCollectedPaymentsTotal();
        decimal total = Collected + Outstanding;
        if (total > 0) CollectionRate = Collected * 100 / total;
        else CollectionRate = 0;
        BottomChartData = JsonSerializer.Serialize(new { collected = Collected, outstanding = Outstanding });
    }
}
