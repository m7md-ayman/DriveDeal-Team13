using DriveDeal_Team13.Models;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class DashboardModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    public AdminDashboardData? Data { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Data = await Store.GetDashboardAsync(cancellationToken);
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
