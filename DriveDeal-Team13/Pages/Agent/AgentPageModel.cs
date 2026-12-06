using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages.Agent;

public abstract class AgentPageModel(IConfiguration configuration) : PageModel
{
    protected AgentStore Store { get; } = new(configuration);
    public int AgentId => int.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : 0;
    public string AgentName => HttpContext.Session.GetString("UserName") ?? "Sales agent";
    public string? DatabaseError { get; protected set; }
    protected void ShowDatabaseError() => DatabaseError = "Could not connect to the Test database. Check SQL Server and appsettings.Development.json.";

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (HttpContext.Session.GetString("UserRole") != "Sales_Agent" || AgentId == 0)
            context.Result = new RedirectToPageResult("/Login");
        base.OnPageHandlerExecuting(context);
    }
}
