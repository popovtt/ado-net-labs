using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Cities;

public class DetailsModel(PhoneCallsContext db) : PageModel
{
    public City City { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var city = await db.Cities
            .Include(c => c.Calls).ThenInclude(c => c.Subscriber)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CityId == id);
        if (city is null) return NotFound();

        City = city;
        return Page();
    }
}
