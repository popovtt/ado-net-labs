using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Pages;

public class IndexModel(PhoneCallsContext db) : PageModel
{
    public int SubscribersCount { get; private set; }
    public int CitiesCount { get; private set; }
    public int CallsCount { get; private set; }
    public decimal TotalCost { get; private set; }
    public List<ReportRow> Report { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var report = await db.Subscribers
            .AsNoTracking()
            .Select(s => new ReportRow
            {
                SubscriberId = s.SubscriberId,
                Subscriber = s.LastName + " " + s.FirstName + (s.MiddleName != null ? " " + s.MiddleName : ""),
                Phone = s.PhoneNumber,
                Calls = s.Calls.Count(),
                Cities = s.Calls.Select(c => c.CityId).Distinct().Count(),
                Minutes = s.Calls.Sum(c => c.DurationMin),
                Total = s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute),
            })
            .ToListAsync();

        SubscribersCount = report.Count;
        CitiesCount = await db.Cities.CountAsync();
        CallsCount = report.Sum(r => r.Calls);
        TotalCost = report.Sum(r => r.Total);
        Report = report.OrderByDescending(r => r.Total).ThenBy(r => r.Subscriber).ToList();
    }
}
