using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMvcApp.Data;
using PhoneCallsMvcApp.Models;

namespace PhoneCallsMvcApp.Controllers;

public class CitiesController(PhoneCallsContext db) : Controller
{
    private const string Fields = "CityName,PhoneCode,TariffPerMinute";

    // GET: /Cities
    public async Task<IActionResult> Index() =>
        View(await db.Cities.Include(c => c.Calls).AsNoTracking().OrderBy(c => c.CityName).ToListAsync());

    // GET: /Cities/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var city = await db.Cities
            .Include(c => c.Calls).ThenInclude(c => c.Subscriber)
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.CityId == id);
        return city is null ? NotFound() : View(city);
    }

    // GET: /Cities/Create
    public IActionResult Create() => View(new City());

    // POST: /Cities/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] City city)
    {
        await ValidateUniqueAsync(city);
        if (!ModelState.IsValid) return View(city);

        db.Cities.Add(city);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{city.CityName}» додано.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Cities/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var city = await db.Cities.FindAsync(id);
        return city is null ? NotFound() : View(city);
    }

    // POST: /Cities/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CityId," + Fields)] City city)
    {
        if (id != city.CityId) return NotFound();

        await ValidateUniqueAsync(city);
        if (!ModelState.IsValid) return View(city);

        if (!await db.Cities.AnyAsync(c => c.CityId == id)) return NotFound();

        db.Cities.Update(city);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{city.CityName}» збережено.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Cities/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var city = await db.Cities.Include(c => c.Calls).AsNoTracking()
            .FirstOrDefaultAsync(c => c.CityId == id);
        return city is null ? NotFound() : View(city);
    }

    // POST: /Cities/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var city = await db.Cities.Include(c => c.Calls).FirstOrDefaultAsync(c => c.CityId == id);
        if (city is null) return RedirectToAction(nameof(Index));

        if (city.Calls.Count > 0)
        {
            TempData["Error"] = "Не можна видалити місто, з яким є розмови. Спочатку видаліть ці розмови.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        db.Cities.Remove(city);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Місто «{city.CityName}» видалено.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueAsync(City c)
    {
        if (await db.Cities.AnyAsync(x => x.CityName == c.CityName && x.CityId != c.CityId))
            ModelState.AddModelError(nameof(City.CityName), "Місто з такою назвою вже існує");
        if (await db.Cities.AnyAsync(x => x.PhoneCode == c.PhoneCode && x.CityId != c.CityId))
            ModelState.AddModelError(nameof(City.PhoneCode), "Місто з таким кодом уже існує");
    }
}
