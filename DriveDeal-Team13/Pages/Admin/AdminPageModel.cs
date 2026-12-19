using DriveDeal_Team13.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages.Admin;

public abstract class AdminPageModel(IConfiguration configuration) : PageModel
{
    protected AdminStore Store { get; } = new(configuration);
    public int AdminId => int.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : 0;
    public string AdminName => HttpContext.Session.GetString("UserName") ?? "Administrator";
    public string? DatabaseError { get; protected set; }

    protected void ShowDatabaseError() =>
        DatabaseError = "DriveDeal could not connect to the showroom database. Check SQL Server and appsettings.Development.json, then try again.";

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (context.HttpContext.Session.GetString("UserRole") != "Admin" || AdminId <= 0)
            context.Result = new RedirectToPageResult("/Login");
        base.OnPageHandlerExecuting(context);
    }
}
