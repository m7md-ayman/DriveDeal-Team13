using System.ComponentModel.DataAnnotations;
using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class AccountsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public string? Tab { get; set; } = "Customers";
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; } = "All";

    public List<AdminCustomerRow> Customers { get; private set; } = [];
    public List<AdminAgentRow> Agents { get; private set; } = [];
    public List<AdminOption> ActiveAgents { get; private set; } = [];

    [BindProperty] public int EditId { get; set; }
    [BindProperty] public bool IsEdit { get; set; }
    [BindProperty] public string? AccountType { get; set; } = "Customer";
    [BindProperty] public string? Username { get; set; } = "";
    [BindProperty] public string? FirstName { get; set; } = "";
    [BindProperty] public string? LastName { get; set; } = "";
    [BindProperty] public string? Email { get; set; } = "";
    [BindProperty] public string? Phone { get; set; } = "";
    [BindProperty, DataType(DataType.Password)] public string? Password { get; set; } = "";
    [BindProperty] public string? AccountStatus { get; set; } = "Active";
    [BindProperty] public int AssignedAgentId { get; set; }
    [BindProperty, DataType(DataType.Date)] public DateTime HireDate { get; set; } = DateTime.Today;
    [BindProperty] public decimal CommissionRate { get; set; } = 3.00m;

    public int TotalCustomers { get; private set; }
    public int TotalAgents { get; private set; }
    public int ActiveCount { get; private set; }
    public int SuspendedCount { get; private set; }

    public async Task OnGetAsync(int? edit, CancellationToken cancellationToken)
    {
        if (Tab is not ("Customers" or "Agents")) Tab = "Customers";
        AccountType = Tab == "Agents" ? "Agent" : "Customer";
        await LoadAsync(cancellationToken);

        if (edit.HasValue)
        {
            if (Tab == "Agents")
            {
                var agent = Agents.FirstOrDefault(a => a.Id == edit.Value);
                if (agent is not null)
                {
                    IsEdit = true;
                    EditId = agent.Id;
                    AccountType = "Agent";
                    Username = agent.Username;
                    FirstName = agent.FirstName;
                    LastName = agent.LastName;
                    Email = agent.Email;
                    Phone = agent.Phone;
                    AccountStatus = agent.Status;
                    HireDate = agent.HireDate;
                    CommissionRate = agent.CommissionRate;
                }
            }
            else
            {
                var customer = Customers.FirstOrDefault(c => c.Id == edit.Value);
                if (customer is not null)
                {
                    IsEdit = true;
                    EditId = customer.Id;
                    AccountType = "Customer";
                    Username = customer.Username;
                    FirstName = customer.FirstName;
                    LastName = customer.LastName;
                    Email = customer.Email;
                    Phone = customer.Phone;
                    AccountStatus = customer.Status;
                    AssignedAgentId = customer.AssignedAgentId;
                }
            }
        }
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        Tab = AccountType == "Agent" ? "Agents" : "Customers";
        var first = (FirstName ?? "").Trim();
        var last = (LastName ?? "").Trim();
        var user = (Username ?? "").Trim();
        var email = (Email ?? "").Trim();
        var phone = (Phone ?? "").Trim();
        var pwd = Password ?? "";
        var status = string.IsNullOrWhiteSpace(AccountStatus) ? "Active" : AccountStatus;

        ModelState.Clear();
        if (string.IsNullOrWhiteSpace(first) || string.IsNullOrWhiteSpace(last) || string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            ModelState.AddModelError(string.Empty, "First name, last name, and a valid email address are required.");

        if (!IsEdit)
        {
            if (string.IsNullOrWhiteSpace(user) || user.Length < 3)
                ModelState.AddModelError(string.Empty, "Username must be at least 3 characters.");
            if (string.IsNullOrWhiteSpace(pwd) || pwd.Length < 8)
                ModelState.AddModelError(string.Empty, "Password must be at least 8 characters for a new account.");
        }
        else if (!string.IsNullOrWhiteSpace(pwd) && pwd.Length < 8)
        {
            ModelState.AddModelError(string.Empty, "New password must be at least 8 characters.");
        }

        if (AccountType == "Customer" && AssignedAgentId <= 0)
            ModelState.AddModelError(string.Empty, "Please select a sales agent to assign to this customer.");

        if (AccountType == "Agent" && (CommissionRate < 0 || CommissionRate > 100))
            ModelState.AddModelError(string.Empty, "Commission rate must be between 0% and 100%.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        try
        {
            if (AccountType == "Agent")
            {
                if (IsEdit)
                {
                    await Store.UpdateSalesAgentAsync(EditId, first, last, email, phone, status, HireDate, CommissionRate, pwd, cancellationToken);
                    TempData["Notice"] = "Sales agent account updated.";
                }
                else
                {
                    await Store.CreateSalesAgentAsync(AdminId, user, first, last, email, phone, pwd, HireDate, CommissionRate, cancellationToken);
                    TempData["Notice"] = $"Sales agent account '{user}' created.";
                }
            }
            else
            {
                if (IsEdit)
                {
                    await Store.UpdateCustomerAsync(AdminId, EditId, first, last, email, phone, status, AssignedAgentId, pwd, cancellationToken);
                    TempData["Notice"] = "Customer account updated.";
                }
                else
                {
                    await Store.CreateCustomerAsync(AdminId, user, first, last, email, phone, pwd, AssignedAgentId, cancellationToken);
                    TempData["Notice"] = $"Customer account '{user}' created.";
                }
            }
            return RedirectToPage(new { tab = Tab });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadAsync(cancellationToken);
            return Page();
        }
        catch
        {
            ShowDatabaseError();
            await LoadAsync(cancellationToken);
            return Page();
        }
    }

    public async Task<IActionResult> OnPostToggleStatusAsync(int id, string accountType, CancellationToken cancellationToken)
    {
        var targetTab = accountType == "Agent" ? "Agents" : "Customers";
        try
        {
            var changed = await Store.ToggleManagedAccountStatusAsync(id, accountType, cancellationToken);
            if (changed) TempData["Notice"] = "Account status updated.";
            else TempData["Error"] = "Account status could not be changed.";
        }
        catch
        {
            TempData["Error"] = "Database error while updating account status.";
        }
        return RedirectToPage(new { tab = targetTab, search = Search, statusFilter = StatusFilter });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, string accountType, CancellationToken cancellationToken)
    {
        var targetTab = accountType == "Agent" ? "Agents" : "Customers";
        try
        {
            if (accountType == "Agent")
            {
                await Store.DeleteSalesAgentAsync(id, cancellationToken);
                TempData["Notice"] = "Sales agent account deleted.";
            }
            else
            {
                await Store.DeleteCustomerAsync(id, cancellationToken);
                TempData["Notice"] = "Customer account deleted.";
            }
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not delete this account.";
        }
        return RedirectToPage(new { tab = targetTab });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var allCustomers = await Store.GetCustomersAsync(cancellationToken);
            var allAgents = await Store.GetSalesAgentsAsync(cancellationToken);
            ActiveAgents = await Store.GetActiveAgentOptionsAsync(cancellationToken);

            TotalCustomers = allCustomers.Count;
            TotalAgents = allAgents.Count;
            ActiveCount = allCustomers.Count(c => c.Status == "Active") + allAgents.Count(a => a.Status == "Active");
            SuspendedCount = allCustomers.Count(c => c.Status == "Suspended") + allAgents.Count(a => a.Status == "Suspended");

            var statusFilter = string.IsNullOrWhiteSpace(StatusFilter) ? "All" : StatusFilter;
            var q = (Search ?? "").Trim();
            Customers = allCustomers
                .Where(c => statusFilter == "All" || c.Status == statusFilter)
                .Where(c => string.IsNullOrEmpty(q)
                    || c.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.Username.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || c.Email.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();

            Agents = allAgents
                .Where(a => statusFilter == "All" || a.Status == statusFilter)
                .Where(a => string.IsNullOrEmpty(q)
                    || a.FullName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || a.Username.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || a.Email.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
