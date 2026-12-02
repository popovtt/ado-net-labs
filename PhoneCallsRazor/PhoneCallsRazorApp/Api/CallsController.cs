using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Api;

/// <summary>Web API для телефонних розмов.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CallsController(PhoneCallsContext db, DataRules rules) : ControllerBase
{
    /// <summary>Список розмов з фільтром за абонентом і/або містом.</summary>
    [HttpGet]
    public async Task<List<CallDto>> GetAll(int? subscriberId, int? cityId)
    {
        var query = db.Calls.AsNoTracking();
        if (subscriberId is > 0) query = query.Where(c => c.SubscriberId == subscriberId);
        if (cityId is > 0) query = query.Where(c => c.CityId == cityId);
        return await ToDto(query.OrderBy(c => c.CallDate)).ToListAsync();
    }

    /// <summary>Одна розмова за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CallDto>> GetById(int id) =>
        await ToDto(db.Calls.Where(c => c.CallId == id)).FirstOrDefaultAsync() is { } dto ? dto : NotFound();

    /// <summary>Створити розмову.</summary>
    /// <remarks>Тіло: { "subscriberId": 1, "cityId": 2, "callDate": "2026-11-30T14:20:00", "durationMin": 10 }</remarks>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CallDto>> Create(Call? call)
    {
        if (call is null) return this.UkrainianValidationProblem();
        call.CallId = 0;
        ModelState.AddErrors(await rules.CheckCallAsync(call));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Calls.Add(call);
        await db.SaveChangesAsync();
        var dto = await ToDto(db.Calls.Where(c => c.CallId == call.CallId)).FirstAsync();
        return CreatedAtAction(nameof(GetById), new { id = call.CallId }, dto);
    }

    /// <summary>Змінити розмову.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, Call? call)
    {
        if (call is null) return this.UkrainianValidationProblem();
        if (!await db.Calls.AnyAsync(c => c.CallId == id)) return NotFound();

        call.CallId = id;
        ModelState.AddErrors(await rules.CheckCallAsync(call));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Calls.Update(call);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Видалити розмову.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var call = await db.Calls.FindAsync(id);
        if (call is null) return NotFound();

        db.Calls.Remove(call);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Проєкція розмов у DTO; навігаційні властивості EF перетворює на JOIN.</summary>
    private static IQueryable<CallDto> ToDto(IQueryable<Call> query) =>
        query.Select(c => new CallDto(
            c.CallId,
            c.CallDate,
            c.SubscriberId,
            c.Subscriber.LastName + " " + c.Subscriber.FirstName
                + (c.Subscriber.MiddleName != null ? " " + c.Subscriber.MiddleName : ""),
            c.Subscriber.PhoneNumber,
            c.CityId,
            c.City.CityName,
            c.City.PhoneCode,
            c.DurationMin,
            c.City.TariffPerMinute,
            c.DurationMin * c.City.TariffPerMinute));
}
