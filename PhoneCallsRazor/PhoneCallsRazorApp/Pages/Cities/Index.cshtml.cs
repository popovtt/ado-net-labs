using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Cities;

public class IndexModel(PhoneCallsContext db) : PageModel
{
    public List<City> Cities { get; private set; } = new();

    public async Task OnGetAsync() =>
        Cities = await db.Cities.Include(c => c.Calls).AsNoTracking().OrderBy(c => c.CityName).ToListAsync();
}
