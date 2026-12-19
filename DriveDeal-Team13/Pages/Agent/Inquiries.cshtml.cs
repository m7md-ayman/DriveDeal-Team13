using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;

namespace DriveDeal_Team13.Pages.Agent;

public sealed class InquiriesModel : AgentPageModel
{
    public InquiriesModel(IConfiguration configuration) : base(configuration)
    {
    }

    public List<AgentInquiry> Inquiries { get; private set; } = new List<AgentInquiry>();
    [BindProperty]
    public int InquiryId { get; set; }
    [BindProperty]
    public string Reply { get; set; } = "";
    [BindProperty(SupportsGet = true)]
    public string Filter { get; set; } = "All";

    public void OnGet()
    {
        Load();
    }

    public IActionResult OnPostReply()
    {
        if (string.IsNullOrWhiteSpace(Reply) || Reply.Length > 4000)
        {
            ModelState.AddModelError(nameof(Reply), "Write a reply (maximum 4,000 characters).");
            Load();
            return Page();
        }
        try
        {
            var changed = Store.Reply(AgentId, InquiryId, Reply.Trim());
            TempData[changed ? "Notice" : "Error"] = changed ? "Reply sent successfully." : "This inquiry is no longer pending or not assigned to you.";
        }
        catch
        {
            TempData["Error"] = "Could not save the reply.";
        }
        return RedirectToPage();
    }

    private void Load()
    {
        try
        {
            Inquiries.Clear();
            foreach (AgentInquiry item in Store.Inquiries(AgentId))
            {
                if (Filter == "All" || item.Status == Filter)
                {
                    Inquiries.Add(item);
                }
            }
        }
        catch
        {
            ShowDatabaseError();
        }
    }
}
