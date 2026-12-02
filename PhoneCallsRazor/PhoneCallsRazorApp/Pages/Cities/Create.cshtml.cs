using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages.Cities;

public class CreateModel(PhoneCallsContext db, DataRules rules) : PageModel
{
    [BindProperty]
    public City City { get; set; } = new();

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        City.CityId = 0;
        ModelState.AddErrors(await rules.CheckCityAsync(City), nameof(City));
        if (!ModelState.IsValid) return Page();

        db.Cities.Add(City);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{City.CityName}» додано.";
        return RedirectToPage("Index");
    }
}
