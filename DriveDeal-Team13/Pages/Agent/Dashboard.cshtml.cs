using System.Text.Json;
using DriveDeal_Team13.Models;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class DashboardModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    public int SalesCount { get; private set; }
    public decimal SalesValue { get; private set; }
    public decimal Commission { get; private set; }
    public int PendingTasks { get; private set; }
    public List<AgentInquiry> PendingInquiries { get; private set; } = [];
    public List<AgentDrive> TodayDrives { get; private set; } = [];
    public string ChartData { get; private set; } = "{}";

    public async Task OnGetAsync()
    {
        try
        {
            var sales = (await Store.SalesAsync(AgentId)).Where(s => s.Status != "Reserved").ToList();
            var inquiries = await Store.InquiriesAsync(AgentId);
            var drives = await Store.DrivesAsync(AgentId);
            var rate = await Store.CommissionRateAsync(AgentId);
            SalesCount = sales.Count;
            SalesValue = sales.Sum(s => s.Price);
            Commission = Math.Round(SalesValue * rate / 100m, 2);
            PendingInquiries = inquiries.Where(i => i.Status == "Assigned").Take(5).ToList();
            TodayDrives = drives.Where(d => d.Date.Date == DateTime.Today).OrderBy(d => d.Time).ToList();
            PendingTasks = inquiries.Count(i => i.Status == "Assigned") + drives.Count(d => d.Status == "Pending");
            var start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
            var months = Enumerable.Range(0, 6).Select(i => start.AddMonths(i)).ToList();
            var totals = months.Select(m => sales.Where(s => s.Date.Year == m.Year && s.Date.Month == m.Month).Sum(s => s.Price)).ToArray();
            ChartData = JsonSerializer.Serialize(new
            {
                labels = months.Select(m => m.ToString("MMM yyyy")).ToArray(),
                sales = totals,
                commissions = totals.Select(x => Math.Round(x * rate / 100m, 2)).ToArray(),
                cash = sales.Count(s => s.PaymentType == "Cash"),
                installment = sales.Count(s => s.PaymentType == "Installment"),
                replied = inquiries.Count(i => i.Status == "Replied"),
                pending = inquiries.Count(i => i.Status == "Assigned")
            });
        }
        catch { ShowDatabaseError(); }
    }
}
