using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMvcApp.Data;
using PhoneCallsMvcApp.Models;

namespace PhoneCallsMvcApp.Controllers;

public class HomeController(PhoneCallsContext db) : Controller
{
    /// <summary>Головна сторінка: загальна статистика і підсумки по абонентах.</summary>
    public async Task<IActionResult> Index()
    {
        var report = await db.Subscribers
            .AsNoTracking()
            .Select(s => new ReportRow
            {
                SubscriberId = s.SubscriberId,
                Subscriber = s.LastName + " " + s.FirstName + " " + (s.MiddleName ?? ""),
                Phone = s.PhoneNumber,
                Calls = s.Calls.Count(),
                Cities = s.Calls.Select(c => c.CityId).Distinct().Count(),
                Minutes = s.Calls.Sum(c => c.DurationMin),
                Total = s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute),
            })
            .ToListAsync();

        var model = new HomeViewModel
        {
            SubscribersCount = report.Count,
            CitiesCount = await db.Cities.CountAsync(),
            CallsCount = report.Sum(r => r.Calls),
            TotalCost = report.Sum(r => r.Total),
            Report = report.OrderByDescending(r => r.Total).ThenBy(r => r.Subscriber).ToList(),
        };
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
