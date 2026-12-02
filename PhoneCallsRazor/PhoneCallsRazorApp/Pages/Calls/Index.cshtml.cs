using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PhoneCallsRazorApp.Pages.Calls;

/// <summary>
/// Сторінка лише віддає розмітку. Дані завантажуються та змінюються в браузері
/// через Web API (/api/calls, /api/subscribers, /api/cities) — див. wwwroot/js/calls.js.
/// </summary>
public class IndexModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? SubscriberId { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CityId { get; set; }

    public void OnGet() { }
}
