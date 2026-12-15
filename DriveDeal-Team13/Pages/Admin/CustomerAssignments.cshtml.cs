using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class CustomerAssignmentsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public int? AgentFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";

    public List<AdminCustomerRow> Customers { get; private set; } = [];
    public List<AdminAgentRow> Agents { get; private set; } = [];
    public List<AdminOption> ActiveAgents { get; private set; } = [];
    public int TotalCustomers { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAssignAsync(int customerId, int agentId, CancellationToken cancellationToken)
    {
        if (customerId <= 0 || agentId <= 0)
        {
            TempData["Error"] = "Choose a valid active sales agent.";
            return RedirectToPage(new { agentFilter = AgentFilter, search = Search });
        }

        try
        {
            await Store.AssignCustomerToAgentAsync(AdminId, customerId, agentId, cancellationToken);
            TempData["Notice"] = $"Customer #{customerId} assigned to sales agent #{agentId}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not update customer assignment.";
        }

        return RedirectToPage(new { agentFilter = AgentFilter, search = Search });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var allCustomers = await Store.GetCustomersAsync(cancellationToken);
            Agents = await Store.GetSalesAgentsAsync(cancellationToken);
            ActiveAgents = await Store.GetActiveAgentOptionsAsync(cancellationToken);
            TotalCustomers = allCustomers.Count;

            var q = (Search ?? "").Trim();
            Customers = allCustomers
                .Where(c => !AgentFilter.HasValue || c.AssignedAgentId == AgentFilter.Value)
                .Where(c => string.IsNullOrEmpty(q)
                    || c.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.Email.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.AssignedAgentName.Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.FirstName)
                .ThenBy(c => c.LastName)
                .ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
