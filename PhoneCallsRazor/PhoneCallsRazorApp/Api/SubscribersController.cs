using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Api;

/// <summary>Web API для абонентів.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class SubscribersController(PhoneCallsContext db, DataRules rules) : ControllerBase
{
    /// <summary>Список абонентів (необов'язковий пошук за прізвищем, ім'ям або номером).</summary>
    [HttpGet]
    public async Task<List<Subscriber>> GetAll(string? search)
    {
        var query = db.Subscribers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(s => s.LastName.Contains(search) || s.FirstName.Contains(search) || s.PhoneNumber.Contains(search));
        return await query.OrderBy(s => s.LastName).ThenBy(s => s.FirstName).ToListAsync();
    }

    /// <summary>Один абонент за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Subscriber>> GetById(int id) =>
        await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(s => s.SubscriberId == id) is { } s ? s : NotFound();

    /// <summary>Створити абонента.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Subscriber>> Create(Subscriber? subscriber)
    {
        if (subscriber is null) return this.UkrainianValidationProblem();
        subscriber.SubscriberId = 0;
        ModelState.AddErrors(await rules.CheckSubscriberAsync(subscriber));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Subscribers.Add(subscriber);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = subscriber.SubscriberId }, subscriber);
    }

    /// <summary>Змінити абонента.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, Subscriber? subscriber)
    {
        if (subscriber is null) return this.UkrainianValidationProblem();
        if (!await db.Subscribers.AnyAsync(s => s.SubscriberId == id)) return NotFound();

        subscriber.SubscriberId = id;
        ModelState.AddErrors(await rules.CheckSubscriberAsync(subscriber));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Subscribers.Update(subscriber);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Видалити абонента (лише якщо в нього немає розмов).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var subscriber = await db.Subscribers.FindAsync(id);
        if (subscriber is null) return NotFound();

        if (await rules.WhyCannotDeleteSubscriberAsync(id) is { } reason)
            return Problem(title: reason, statusCode: StatusCodes.Status409Conflict);

        db.Subscribers.Remove(subscriber);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
