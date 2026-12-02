using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Subscribers;

public class IndexModel(PhoneCallsContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    public List<Subscriber> Subscribers { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var query = db.Subscribers.Include(s => s.Calls).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var search = Search.Trim();
            query = query.Where(s => s.LastName.Contains(search) || s.FirstName.Contains(search) || s.PhoneNumber.Contains(search));
        }
        Subscribers = await query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync();
    }
}
