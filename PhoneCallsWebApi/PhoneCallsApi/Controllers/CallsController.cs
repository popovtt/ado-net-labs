using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsApi.Data;
using PhoneCallsApi.Dtos;
using PhoneCallsApi.Models;

namespace PhoneCallsApi.Controllers;

/// <summary>Телефонні розмови: CRUD і фільтр за абонентом / містом.</summary>
[Route("api/calls")]
public class CallsController(PhoneCallsContext db, DataRules rules) : ApiControllerBase
{
    /// <summary>Розмови (новіші спершу) з підсумком хвилин і суми за фільтром.</summary>
    [HttpGet]
    public async Task<CallListDto> List(int? subscriberId, int? cityId, CancellationToken ct)
    {
        var query = db.Calls.AsNoTracking();
        if (subscriberId is > 0) query = query.Where(c => c.SubscriberId == subscriberId);
        if (cityId is > 0) query = query.Where(c => c.CityId == cityId);

        var items = await Project(query.OrderByDescending(c => c.CallDate)).ToListAsync(ct);
        return new CallListDto(items, items.Sum(c => c.DurationMin), items.Sum(c => c.Cost));
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CallDto>> Get(int id, CancellationToken ct)
    {
        var call = await Project(db.Calls.AsNoTracking().Where(c => c.CallId == id)).FirstOrDefaultAsync(ct);
        return call is null ? NotFoundProblem("Розмову не знайдено") : call;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CallDto>> Create(CallInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = new Call();
        Apply(input, entity);

        if (ValidationResult(await rules.CheckCallAsync(entity)) is { } invalid) return invalid;

        db.Calls.Add(entity);
        await db.SaveChangesAsync(ct);
        var dto = await Project(db.Calls.AsNoTracking().Where(c => c.CallId == entity.CallId)).FirstAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = entity.CallId }, dto);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(int id, CallInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = await db.Calls.FindAsync([id], ct);
        if (entity is null) return NotFoundProblem("Розмову не знайдено — можливо, її вже видалено");

        Apply(input, entity);
        if (ValidationResult(await rules.CheckCallAsync(entity)) is { } invalid) return invalid;

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await db.Calls.Where(c => c.CallId == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFoundProblem("Розмову вже видалено") : NoContent();
    }

    /// <summary>Вартість обчислюється в запиті (DurationMin × TariffPerMinute), у БД не зберігається — 3НФ.</summary>
    private static IQueryable<CallDto> Project(IQueryable<Call> query) =>
        query.Select(c => new CallDto(
            c.CallId,
            c.SubscriberId, c.Subscriber.LastName + " " + c.Subscriber.FirstName,
            c.CityId, c.City.CityName, c.City.PhoneCode,
            c.CallDate, c.DurationMin, c.City.TariffPerMinute,
            c.DurationMin * c.City.TariffPerMinute));

    private static void Apply(CallInput input, Call e)
    {
        // Відсутні значення вже дали помилки [Required]; тут лише щоб DataRules перевірили решту полів.
        // Секунди відкидаються (у БД datetime2(0)).
        var d = input.CallDate ?? DateTime.MinValue;
        e.SubscriberId = input.SubscriberId ?? 0;
        e.CityId = input.CityId ?? 0;
        e.CallDate = new DateTime(d.Year, d.Month, d.Day, d.Hour, d.Minute, 0);
        e.DurationMin = input.DurationMin ?? 0;
    }
}
