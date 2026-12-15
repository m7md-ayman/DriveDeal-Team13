using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Admin;

public sealed class InquiryAssignmentsModel(IConfiguration configuration) : AdminPageModel(configuration)
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public string? SenderType { get; set; } = "All";
    [BindProperty(SupportsGet = true)] public int? AgentFilter { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; } = "";

    public List<AdminInquiryRow> Inquiries { get; private set; } = [];
    public List<AdminOption> ActiveAgents { get; private set; } = [];
    public List<AdminOption> AllAgents { get; private set; } = [];

    public int UnassignedCount { get; private set; }
    public int AssignedCount { get; private set; }
    public int RepliedCount { get; private set; }
    public int TotalCount { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAssignAsync(int inquiryId, int agentId, CancellationToken cancellationToken)
    {
        if (inquiryId <= 0 || agentId <= 0)
        {
            TempData["Error"] = "Choose an active sales agent to assign this inquiry.";
            return RedirectToPage(new { status = Status, senderType = SenderType, agentFilter = AgentFilter, search = Search });
        }

        try
        {
            await Store.AssignInquiryAsync(AdminId, inquiryId, agentId, cancellationToken);
            TempData["Notice"] = $"Inquiry #{inquiryId} assigned to sales agent #{agentId}.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not assign inquiry.";
        }

        return RedirectToPage(new { status = Status, senderType = SenderType, agentFilter = AgentFilter, search = Search });
    }

    public async Task<IActionResult> OnPostUnassignAsync(int inquiryId, CancellationToken cancellationToken)
    {
        try
        {
            await Store.UnassignInquiryAsync(inquiryId, cancellationToken);
            TempData["Notice"] = $"Inquiry #{inquiryId} unassigned and returned to the queue.";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch
        {
            TempData["Error"] = "Could not unassign inquiry.";
        }

        return RedirectToPage(new { status = Status, senderType = SenderType, agentFilter = AgentFilter, search = Search });
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            ActiveAgents = await Store.GetActiveAgentOptionsAsync(cancellationToken);
            AllAgents = await Store.GetAllAgentOptionsAsync(cancellationToken);
            var all = await Store.GetInquiriesAsync(cancellationToken);

            TotalCount = all.Count;
            UnassignedCount = all.Count(i => i.Status == "Unassigned" || !i.AgentId.HasValue);
            AssignedCount = all.Count(i => i.Status == "Assigned");
            RepliedCount = all.Count(i => i.Status == "Replied");

            var status = string.IsNullOrWhiteSpace(Status) ? "All" : Status;
            var senderType = string.IsNullOrWhiteSpace(SenderType) ? "All" : SenderType;
            var q = (Search ?? "").Trim();
            Inquiries = all
                .Where(i => status == "All"
                    || (status == "Unassigned" && (i.Status == "Unassigned" || !i.AgentId.HasValue))
                    || i.Status == status)
                .Where(i => senderType == "All" || i.SenderType == senderType)
                .Where(i => !AgentFilter.HasValue || i.AgentId == AgentFilter.Value)
                .Where(i => string.IsNullOrEmpty(q)
                    || i.SenderName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || i.Message.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || i.CarLabel.Contains(q, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
        catch { ShowDatabaseError(); }
    }
}
