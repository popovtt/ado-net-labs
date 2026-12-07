using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsApi.Data;
using PhoneCallsApi.Dtos;
using PhoneCallsApi.Models;

namespace PhoneCallsApi.Controllers;

/// <summary>Абоненти: CRUD і пошук.</summary>
[Route("api/subscribers")]
public class SubscribersController(PhoneCallsContext db, DataRules rules) : ApiControllerBase
{
    /// <summary>Список абонентів; search — пошук за ПІБ, телефоном або вулицею.</summary>
    [HttpGet]
    public async Task<List<SubscriberListItem>> List(string? search, CancellationToken ct)
    {
        var query = db.Subscribers.AsNoTracking();
        var s = search?.Trim();
        if (!string.IsNullOrEmpty(s))
            query = query.Where(x => x.LastName.Contains(s) || x.FirstName.Contains(s)
                                     || (x.MiddleName != null && x.MiddleName.Contains(s))
                                     || x.PhoneNumber.Contains(s) || x.Street.Contains(s));

        return await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new SubscriberListItem(
                x.SubscriberId,
                x.LastName + " " + x.FirstName + (x.MiddleName != null ? " " + x.MiddleName : ""),
                x.PhoneNumber,
                x.Street + ", буд. " + x.House + (x.Apartment != null ? ", кв. " + x.Apartment : ""),
                x.Calls.Count()))
            .ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SubscriberDto>> Get(int id, CancellationToken ct)
    {
        var s = await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(x => x.SubscriberId == id, ct);
        return s is null ? NotFoundProblem("Абонента не знайдено") : ToDto(s);
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SubscriberDto>> Create(SubscriberInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = new Subscriber();
        Apply(input, entity);

        if (ValidationResult(await rules.CheckSubscriberAsync(entity)) is { } invalid) return invalid;

        db.Subscribers.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = entity.SubscriberId }, ToDto(entity));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(int id, SubscriberInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = await db.Subscribers.FindAsync([id], ct);
        if (entity is null) return NotFoundProblem("Абонента не знайдено — можливо, його вже видалено");

        Apply(input, entity);
        if (ValidationResult(await rules.CheckSubscriberAsync(entity)) is { } invalid) return invalid;

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        if (await rules.WhyCannotDeleteSubscriberAsync(id) is { } reason)
            return ConflictProblem(reason);

        var deleted = await db.Subscribers.Where(x => x.SubscriberId == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFoundProblem("Абонента вже видалено") : NoContent();
    }

    private static void Apply(SubscriberInput input, Subscriber e)
    {
        e.LastName = input.LastName?.Trim() ?? "";
        e.FirstName = input.FirstName?.Trim() ?? "";
        e.MiddleName = NullIfEmpty(input.MiddleName);
        e.PhoneNumber = input.PhoneNumber?.Trim() ?? "";
        e.Street = input.Street?.Trim() ?? "";
        e.House = input.House?.Trim() ?? "";
        e.Apartment = NullIfEmpty(input.Apartment);
    }

    private static SubscriberDto ToDto(Subscriber s) =>
        new(s.SubscriberId, s.LastName, s.FirstName, s.MiddleName, s.PhoneNumber, s.Street, s.House, s.Apartment);
}
