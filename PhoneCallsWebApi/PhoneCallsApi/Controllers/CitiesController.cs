using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PhoneCallsApi.Data;
using PhoneCallsApi.Dtos;
using PhoneCallsApi.Models;

namespace PhoneCallsApi.Controllers;

/// <summary>Міста й тарифи: CRUD.</summary>
[Route("api/cities")]
public class CitiesController(PhoneCallsContext db, DataRules rules) : ApiControllerBase
{
    /// <summary>Міста з підсумками розмов (кількість, хвилини, сума).</summary>
    [HttpGet]
    public Task<List<CityDto>> List(CancellationToken ct) =>
        Project(db.Cities.AsNoTracking().OrderBy(c => c.CityName)).ToListAsync(ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CityDto>> Get(int id, CancellationToken ct)
    {
        var city = await Project(db.Cities.AsNoTracking().Where(c => c.CityId == id)).FirstOrDefaultAsync(ct);
        return city is null ? NotFoundProblem("Місто не знайдено") : city;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CityDto>> Create(CityInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = new City();
        Apply(input, entity);

        if (ValidationResult(await rules.CheckCityAsync(entity)) is { } invalid) return invalid;

        db.Cities.Add(entity);
        await db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(Get), new { id = entity.CityId },
            new CityDto(entity.CityId, entity.CityName, entity.PhoneCode, entity.TariffPerMinute, 0, 0, 0));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Update(int id, CityInput? input, CancellationToken ct)
    {
        if (input is null) return BadBody();
        var entity = await db.Cities.FindAsync([id], ct);
        if (entity is null) return NotFoundProblem("Місто не знайдено — можливо, його вже видалено");

        Apply(input, entity);
        if (ValidationResult(await rules.CheckCityAsync(entity)) is { } invalid) return invalid;

        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(int id, CancellationToken ct)
    {
        if (await rules.WhyCannotDeleteCityAsync(id) is { } reason)
            return ConflictProblem(reason);

        var deleted = await db.Cities.Where(c => c.CityId == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? NotFoundProblem("Місто вже видалено") : NoContent();
    }

    private static IQueryable<CityDto> Project(IQueryable<City> query) =>
        query.Select(c => new CityDto(
            c.CityId, c.CityName, c.PhoneCode, c.TariffPerMinute,
            c.Calls.Count(),
            c.Calls.Sum(x => x.DurationMin),
            c.Calls.Sum(x => x.DurationMin) * c.TariffPerMinute));

    private static void Apply(CityInput input, City e)
    {
        e.CityName = input.CityName?.Trim() ?? "";
        e.PhoneCode = input.PhoneCode?.Trim() ?? "";
        e.TariffPerMinute = input.TariffPerMinute ?? 0;   // null уже дав помилку [Required]
    }
}
