using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Subscribers;

public class DetailsModel(PhoneCallsContext db) : PageModel
{
    public Subscriber Subscriber { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var subscriber = await db.Subscribers
            .Include(s => s.Calls).ThenInclude(c => c.City)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubscriberId == id);
        if (subscriber is null) return NotFound();

        Subscriber = subscriber;
        return Page();
    }
}
