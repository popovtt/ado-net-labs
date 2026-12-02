using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Cities;

public class EditModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    [BindProperty]
    public City City { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var city = await db.Cities.FindAsync(id);
        if (city is null) return NotFound();
        City = city;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!await db.Cities.AnyAsync(c => c.CityId == id)) return NotFound();

        City.CityId = id;
        ModelState.AddErrors(await rules.CheckCityAsync(City), nameof(City));
        if (!ModelState.IsValid) return Page();

        db.Cities.Update(City);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{City.CityName}» збережено.";
        return RedirectToPage("Index");
    }
}
