using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsApi.Data;
using PhoneCallsApi.Dtos;

namespace PhoneCallsApi.Controllers;

/// <summary>Звіт для головної сторінки.</summary>
[Route("api/report")]
public class ReportController(PhoneCallsContext db) : ApiControllerBase
{
    /// <summary>Статистика й підсумки по абонентах (розмови, різні міста, хвилини, сума).</summary>
    [HttpGet("summary")]
    public async Task<SummaryDto> Summary(CancellationToken ct)
    {
        var rows = await db.Subscribers.AsNoTracking()
            .Select(s => new ReportRowDto(
                s.SubscriberId,
                s.LastName + " " + s.FirstName + (s.MiddleName != null ? " " + s.MiddleName : ""),
                s.PhoneNumber,
                s.Calls.Count(),
                s.Calls.Select(c => c.CityId).Distinct().Count(),
                s.Calls.Sum(c => c.DurationMin),
                s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute)))
            .ToListAsync(ct);

        rows = rows.OrderByDescending(r => r.Total).ThenBy(r => r.Subscriber).ToList();
        return new SummaryDto(rows.Count, await db.Cities.CountAsync(ct), rows.Sum(r => r.Calls),
                              rows.Sum(r => r.Total), rows);
    }
}
