using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Cities;

public class DeleteModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    public City City { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var city = await db.Cities.Include(c => c.Calls).AsNoTracking()
            .FirstOrDefaultAsync(c => c.CityId == id);
        if (city is null) return NotFound();

        City = city;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var city = await db.Cities.FindAsync(id);
        if (city is null) return RedirectToPage("Index");

        if (await rules.WhyCannotDeleteCityAsync(id) is { } reason)
        {
            TempData["Error"] = reason;
            return RedirectToPage(new { id });
        }

        db.Cities.Remove(city);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{city.CityName}» видалено.";
        return RedirectToPage("Index");
    }
}
