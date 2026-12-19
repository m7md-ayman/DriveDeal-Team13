using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class InquiriesModel(IConfiguration configuration) : AgentPageModel(configuration)
{
    public List<AgentInquiry> Inquiries { get; private set; } = [];
    [BindProperty] public int InquiryId { get; set; }
    [BindProperty] public string Reply { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string Filter { get; set; } = "All";

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostReplyAsync()
    {
        if (string.IsNullOrWhiteSpace(Reply) || Reply.Length > 4000)
        {
            ModelState.AddModelError(nameof(Reply), "Write a reply (maximum 4,000 characters).");
            await LoadAsync(); return Page();
        }
        try
        {
            var changed = await Store.ReplyAsync(AgentId, InquiryId, Reply.Trim());
            TempData[changed ? "Notice" : "Error"] = changed ? "Reply sent successfully." : "This inquiry is no longer pending or not assigned to you.";
        }
        catch { TempData["Error"] = "Could not save the reply."; }
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        try { Inquiries = await Store.InquiriesAsync(AgentId); }
        catch { ShowDatabaseError(); }
    }
}
