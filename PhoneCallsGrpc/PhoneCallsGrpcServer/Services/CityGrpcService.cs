using System.Data.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using PhoneCallsGrpcServer.Data;
using Proto = PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>gRPC-сервіс CRUD для міст і тарифів.</summary>
public class CityGrpcService(PhoneCallsContext db, DataRules rules, ChangeNotifier changes)
    : Proto.CityService.CityServiceBase
{
    public override async Task<Proto.CityList> List(Empty request, ServerCallContext context)
    {
        var rows = await db.Cities.AsNoTracking()
            .OrderBy(c => c.CityName)
            .Select(c => new { City = c, Calls = c.Calls.Count(), Minutes = c.Calls.Sum(x => x.DurationMin) })
            .ToListAsync(context.CancellationToken);

        var result = new Proto.CityList();
        result.Items.AddRange(rows.Select(r => r.City.ToProto(r.Calls, r.Minutes)));
        return result;
    }

    public override async Task<Proto.City> Get(Proto.IdRequest request, ServerCallContext context)
    {
        var row = await db.Cities.AsNoTracking()
            .Where(c => c.CityId == request.Id)
            .Select(c => new { City = c, Calls = c.Calls.Count(), Minutes = c.Calls.Sum(x => x.DurationMin) })
            .FirstOrDefaultAsync(context.CancellationToken);

        return row?.City.ToProto(row.Calls, row.Minutes) ?? throw GrpcErrors.NotFound($"Місто #{request.Id} не знайдено");
    }

    public override async Task<Proto.City> Create(Proto.City request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        entity.CityId = 0;
        await ValidateAsync(entity);

        db.Cities.Add(entity);
        await db.SaveChangesAsync(context.CancellationToken);

        changes.Publish(Proto.EntityKind.City, Proto.ChangeKind.Created, entity.CityId, $"місто {entity.Label}");
        return entity.ToProto();
    }

    public override async Task<Proto.City> Update(Proto.City request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        if (!await db.Cities.AnyAsync(c => c.CityId == entity.CityId, context.CancellationToken))
            throw GrpcErrors.NotFound($"Місто #{entity.CityId} не знайдено");
        await ValidateAsync(entity);

        db.Cities.Update(entity);
        try
        {
            await db.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw GrpcErrors.NotFound($"Місто #{entity.CityId} уже видалено");
        }

        changes.Publish(Proto.EntityKind.City, Proto.ChangeKind.Updated, entity.CityId, $"місто {entity.Label}");
        return await Get(new Proto.IdRequest { Id = entity.CityId }, context);
    }

    public override async Task<Empty> Delete(Proto.IdRequest request, ServerCallContext context)
    {
        var entity = await db.Cities.AsNoTracking().FirstOrDefaultAsync(c => c.CityId == request.Id, context.CancellationToken)
                     ?? throw GrpcErrors.NotFound($"Місто #{request.Id} не знайдено");

        if (await rules.WhyCannotDeleteCityAsync(request.Id) is { } reason)
            throw GrpcErrors.FailedPrecondition(reason);

        try
        {
            if (await db.Cities.Where(c => c.CityId == request.Id).ExecuteDeleteAsync(context.CancellationToken) == 0)
                throw GrpcErrors.NotFound($"Місто #{request.Id} уже видалено");
        }
        catch (DbException)
        {
            throw GrpcErrors.FailedPrecondition("Не можна видалити місто, з яким є розмови.");
        }

        changes.Publish(Proto.EntityKind.City, Proto.ChangeKind.Deleted, request.Id, $"місто {entity.Label}");
        return new Empty();
    }

    private async Task ValidateAsync(Models.City entity)
    {
        var errors = GrpcErrors.ValidateAttributes(entity).Merge(await rules.CheckCityAsync(entity));
        if (errors.Count > 0) throw GrpcErrors.Invalid(errors);
    }
}
