using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMvcApp.Data;
using PhoneCallsMvcApp.Models;

namespace PhoneCallsMvcApp.Controllers;

public class CallsController(PhoneCallsContext db) : Controller
{
    private const string Fields = "SubscriberId,CityId,CallDate,DurationMin";

    // GET: /Calls?subscriberId=1&cityId=2
    public async Task<IActionResult> Index(int? subscriberId, int? cityId)
    {
        IQueryable<Call> query = db.Calls
            .Include(c => c.Subscriber)
            .Include(c => c.City)
            .AsNoTracking();

        if (subscriberId is > 0) query = query.Where(c => c.SubscriberId == subscriberId);
        if (cityId is > 0) query = query.Where(c => c.CityId == cityId);

        await FillListsAsync(subscriberId, cityId);
        ViewData["SubscriberId"] = subscriberId;
        ViewData["CityId"] = cityId;
        return View(await query.OrderBy(c => c.CallDate).ToListAsync());
    }

    // GET: /Calls/Create?subscriberId=1
    public async Task<IActionResult> Create(int? subscriberId)
    {
        var now = DateTime.Now;
        var call = new Call
        {
            SubscriberId = subscriberId ?? 0,
            CallDate = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0),
            DurationMin = 1,
        };
        await FillListsAsync(call.SubscriberId, null);
        return View(call);
    }

    // POST: /Calls/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] Call call)
    {
        await ValidateAsync(call);
        if (!ModelState.IsValid)
        {
            await FillListsAsync(call.SubscriberId, call.CityId);
            return View(call);
        }

        db.Calls.Add(call);
        await db.SaveChangesAsync();
        TempData["Message"] = "Розмову додано.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Calls/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var call = await db.Calls.FindAsync(id);
        if (call is null) return NotFound();

        await FillListsAsync(call.SubscriberId, call.CityId);
        return View(call);
    }

    // POST: /Calls/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("CallId," + Fields)] Call call)
    {
        if (id != call.CallId) return NotFound();

        await ValidateAsync(call);
        if (!ModelState.IsValid)
        {
            await FillListsAsync(call.SubscriberId, call.CityId);
            return View(call);
        }

        if (!await db.Calls.AnyAsync(c => c.CallId == id)) return NotFound();

        db.Calls.Update(call);
        await db.SaveChangesAsync();
        TempData["Message"] = "Розмову збережено.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Calls/Delete/5
    public async Task<IActionResult> Delete(int id)
    {
        var call = await db.Calls.Include(c => c.Subscriber).Include(c => c.City).AsNoTracking()
            .FirstOrDefaultAsync(c => c.CallId == id);
        return call is null ? NotFound() : View(call);
    }

    // POST: /Calls/Delete/5
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var call = await db.Calls.FindAsync(id);
        if (call is not null)
        {
            db.Calls.Remove(call);
            await db.SaveChangesAsync();
            TempData["Message"] = "Розмову видалено.";
        }
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(Call call)
    {
        if (!await db.Subscribers.AnyAsync(s => s.SubscriberId == call.SubscriberId))
            ModelState.AddModelError(nameof(Call.SubscriberId), "Оберіть абонента зі списку");
        if (!await db.Cities.AnyAsync(c => c.CityId == call.CityId))
            ModelState.AddModelError(nameof(Call.CityId), "Оберіть місто зі списку");
        if (call.CallDate > DateTime.Now)
            ModelState.AddModelError(nameof(Call.CallDate), "Дата розмови не може бути в майбутньому");
    }

    private async Task FillListsAsync(int? subscriberId, int? cityId)
    {
        var subscribers = await db.Subscribers.AsNoTracking()
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync();
        var cities = await db.Cities.AsNoTracking().OrderBy(c => c.CityName).ToListAsync();

        ViewBag.SubscriberList = new SelectList(subscribers, nameof(Subscriber.SubscriberId), nameof(Subscriber.Label), subscriberId);
        ViewBag.CityList = new SelectList(cities, nameof(City.CityId), nameof(City.Label), cityId);
    }
}
