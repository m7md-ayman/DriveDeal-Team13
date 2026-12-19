using System.Text.Json;
using DriveDeal_Team13.Models;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class DashboardModel : AgentPageModel
{
    public DashboardModel(IConfiguration configuration) : base(configuration)
    {
    }

    public int SalesCount { get; private set; }
    public decimal SalesValue { get; private set; }
    public decimal Commission { get; private set; }
    public int PendingTasks { get; private set; }
    public List<AgentInquiry> PendingInquiries { get; private set; } = new List<AgentInquiry>();
    public List<AgentDrive> TodayDrives { get; private set; } = new List<AgentDrive>();
    public string ChartData { get; private set; } = "{}";

    public void OnGet()
    {
        try
        {
            List<AgentSale> sales = Store.Sales(AgentId);
            List<AgentInquiry> inquiries = Store.Inquiries(AgentId);
            List<AgentDrive> drives = Store.Drives(AgentId);
            decimal rate = Store.CommissionRate(AgentId);

            string[] labels = new string[6];
            decimal[] totals = new decimal[6];
            decimal[] commissions = new decimal[6];
            DateTime firstMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
            int cash = 0;
            int installment = 0;
            int replied = 0;
            int pending = 0;

            foreach (AgentSale sale in sales)
            {
                if (sale.Status == "Reserved")
                {
                    continue;
                }
                SalesCount++;
                SalesValue += sale.Price;
                if (sale.PaymentType == "Cash")
                {
                    cash++;
                }
                if (sale.PaymentType == "Installment")
                {
                    installment++;
                }

                for (int i = 0; i < 6; i++)
                {
                    DateTime month = firstMonth.AddMonths(i);
                    if (sale.Date.Year == month.Year && sale.Date.Month == month.Month)
                    {
                        totals[i] += sale.Price;
                    }
                }
            }
            Commission = Math.Round(SalesValue * rate / 100m, 2);
            for (int i = 0; i < 6; i++)
            {
                labels[i] = firstMonth.AddMonths(i).ToString("MMM yyyy");
                commissions[i] = Math.Round(totals[i] * rate / 100m, 2);
            }

            foreach (AgentInquiry inquiry in inquiries)
            {
                if (inquiry.Status == "Replied")
                {
                    replied++;
                }
                if (inquiry.Status == "Assigned")
                {
                    pending++;
                    PendingTasks++;
                    if (PendingInquiries.Count < 5)
                    {
                        PendingInquiries.Add(inquiry);
                    }
                }
            }
            foreach (AgentDrive drive in drives)
            {
                if (drive.Status == "Pending")
                {
                    PendingTasks++;
                }
                if (drive.Date.Date == DateTime.Today)
                {
                    TodayDrives.Add(drive);
                }
            }
            TodayDrives.Sort((first, second) => first.Time.CompareTo(second.Time));

            ChartData = JsonSerializer.Serialize(new
            {
                labels = labels,
                sales = totals,
                commissions = commissions,
                cash = cash,
                installment = installment,
                replied = replied,
                pending = pending
            });
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
