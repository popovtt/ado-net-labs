using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsRazorApp.Data;
using PhoneCallsRazorApp.Models;

namespace PhoneCallsRazorApp.Api;

/// <summary>Web API для міст і тарифів.</summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CitiesController(PhoneCallsContext db, DataRules rules) : ControllerBase
{
    /// <summary>Список міст.</summary>
    [HttpGet]
    public async Task<List<City>> GetAll() =>
        await db.Cities.AsNoTracking().OrderBy(c => c.CityName).ToListAsync();

    /// <summary>Одне місто за ідентифікатором.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<City>> GetById(int id) =>
        await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.CityId == id) is { } c ? c : NotFound();

    /// <summary>Створити місто.</summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<City>> Create(City? city)
    {
        if (city is null) return this.UkrainianValidationProblem();
        city.CityId = 0;
        ModelState.AddErrors(await rules.CheckCityAsync(city));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Cities.Add(city);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = city.CityId }, city);
    }

    /// <summary>Змінити місто.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, City? city)
    {
        if (city is null) return this.UkrainianValidationProblem();
        if (!await db.Cities.AnyAsync(c => c.CityId == id)) return NotFound();

        city.CityId = id;
        ModelState.AddErrors(await rules.CheckCityAsync(city));
        if (!ModelState.IsValid) return this.UkrainianValidationProblem();

        db.Cities.Update(city);
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Видалити місто (лише якщо з ним немає розмов).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var city = await db.Cities.FindAsync(id);
        if (city is null) return NotFound();

        if (await rules.WhyCannotDeleteCityAsync(id) is { } reason)
            return Problem(title: reason, statusCode: StatusCodes.Status409Conflict);

        db.Cities.Remove(city);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
