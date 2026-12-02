using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMvcApp.Data;
using PhoneCallsMvcApp.Models;

namespace PhoneCallsMvcApp.Controllers;

public class SubscribersController(PhoneCallsContext db) : Controller
{
    private const string Fields = "LastName,FirstName,MiddleName,PhoneNumber,Street,House,Apartment";

    // GET: /Subscribers?search=...
    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Subscribers.Include(s => s.Calls).AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            query = query.Where(s => s.LastName.Contains(search)
                                  || s.FirstName.Contains(search)
                                  || s.PhoneNumber.Contains(search));
        }

        ViewData["Search"] = search;
        return View(await query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync());
    }

    // GET: /Subscribers/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var subscriber = await db.Subscribers
            .Include(s => s.Calls).ThenInclude(c => c.City)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubscriberId == id);
        return subscriber is null ? NotFound() : View(subscriber);
    }

    // GET: /Subscribers/Create
    public IActionResult Create() => View(new Subscriber());

    // POST: /Subscribers/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] Subscriber subscriber)
    {
        await ValidateUniqueAsync(subscriber);
        if (!ModelState.IsValid) return View(subscriber);

        db.Subscribers.Add(subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Абонента «{subscriber.FullName}» додано.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Subscribers/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var subscriber = await db.Subscribers.FindAsync(id);
        return subscriber is null ? NotFound() : View(subscriber);
    }

    // POST: /Subscribers/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("SubscriberId," + Fields)] Subscriber subscriber)
    {
        if (id != subscriber.SubscriberId) return NotFound();

        await ValidateUniqueAsync(subscriber);
        if (!ModelState.IsValid) return View(subscriber);

        if (!await db.Subscribers.AnyAsync(s => s.SubscriberId == id)) return NotFound();

        db.Subscribers.Update(subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Дані абонента «{subscriber.FullName}» збережено.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Subscribers/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var subscriber = await db.Subscribers.Include(s => s.Calls).AsNoTracking()
            .FirstOrDefaultAsync(s => s.SubscriberId == id);
        return subscriber is null ? NotFound() : View(subscriber);
    }

    // POST: /Subscribers/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var subscriber = await db.Subscribers.Include(s => s.Calls)
            .FirstOrDefaultAsync(s => s.SubscriberId == id);
        if (subscriber is null) return RedirectToAction(nameof(Index));

        if (subscriber.Calls.Count > 0)
        {
            TempData["Error"] = "Не можна видалити абонента, у якого є розмови. Спочатку видаліть його розмови.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        db.Subscribers.Remove(subscriber);
        await db.SaveChangesAsync();
        TempData["Message"] = $"Абонента «{subscriber.FullName}» видалено.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateUniqueAsync(Subscriber s)
    {
        if (await db.Subscribers.AnyAsync(x => x.PhoneNumber == s.PhoneNumber && x.SubscriberId != s.SubscriberId))
            ModelState.AddModelError(nameof(Subscriber.PhoneNumber), "Абонент з таким номером уже існує");
    }
}
