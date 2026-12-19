using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DriveDeal_Team13.Pages;

public class IndexModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Guest/BrowseCars");
}
