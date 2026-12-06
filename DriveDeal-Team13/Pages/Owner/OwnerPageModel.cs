using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages.Owner;

public abstract class OwnerPageModel : PageModel
{
    public string OwnerName => HttpContext.Session.GetString("UserName") ?? "";
    public string AccountRole => HttpContext.Session.GetString("UserRole") ?? "Owner";
    public int UserId => int.TryParse(HttpContext.Session.GetString("UserId"), out var id) ? id : 0;
    public string? DatabaseError { get; protected set; }

    protected void SetDatabaseError() => DatabaseError = "DriveDeal could not read or save data in the Test database. Check that SQL Server is running and the connection settings are correct, then try again.";

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        if (context.HttpContext.Session.GetString("UserRole") != "Owner" || UserId <= 0)
            context.Result = new RedirectToPageResult("/Login");
        base.OnPageHandlerExecuting(context);
    }
}
