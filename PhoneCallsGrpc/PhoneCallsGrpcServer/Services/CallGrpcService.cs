using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using PhoneCallsGrpcServer.Data;
using Proto = PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>gRPC-сервіс CRUD для телефонних розмов.</summary>
public class CallGrpcService(PhoneCallsContext db, DataRules rules, ChangeNotifier changes)
    : Proto.CallService.CallServiceBase
{
    public override async Task<Proto.CallList> List(Proto.ListCallsRequest request, ServerCallContext context)
    {
        var query = db.Calls.AsNoTracking().Include(c => c.Subscriber).Include(c => c.City).AsQueryable();
        // optional-поля protobuf: HasXxx показує, чи клієнт задав фільтр
        if (request.HasSubscriberId) query = query.Where(c => c.SubscriberId == request.SubscriberId);
        if (request.HasCityId) query = query.Where(c => c.CityId == request.CityId);

        var calls = await query.OrderByDescending(c => c.CallDate).ToListAsync(context.CancellationToken);

        var result = new Proto.CallList
        {
            TotalMinutes = calls.Sum(c => c.DurationMin),
            TotalCost = calls.Sum(c => c.Cost),
        };
        result.Items.AddRange(calls.Select(c => c.ToProto()));
        return result;
    }

    public override async Task<Proto.Call> Get(Proto.IdRequest request, ServerCallContext context) =>
        (await LoadAsync(request.Id, context.CancellationToken))?.ToProto()
        ?? throw GrpcErrors.NotFound($"Розмову #{request.Id} не знайдено");

    public override async Task<Proto.Call> Create(Proto.Call request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        entity.CallId = 0;
        await ValidateAsync(request, entity);

        db.Calls.Add(entity);
        await db.SaveChangesAsync(context.CancellationToken);

        var saved = (await LoadAsync(entity.CallId, context.CancellationToken))!;
        changes.Publish(Proto.EntityKind.Call, Proto.ChangeKind.Created, saved.CallId, Describe(saved));
        return saved.ToProto();
    }

    public override async Task<Proto.Call> Update(Proto.Call request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        if (!await db.Calls.AnyAsync(c => c.CallId == entity.CallId, context.CancellationToken))
            throw GrpcErrors.NotFound($"Розмову #{entity.CallId} не знайдено");
        await ValidateAsync(request, entity);

        db.Calls.Update(entity);
        try
        {
            await db.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw GrpcErrors.NotFound($"Розмову #{entity.CallId} уже видалено");
        }

        var saved = (await LoadAsync(entity.CallId, context.CancellationToken))!;
        changes.Publish(Proto.EntityKind.Call, Proto.ChangeKind.Updated, saved.CallId, Describe(saved));
        return saved.ToProto();
    }

    public override async Task<Empty> Delete(Proto.IdRequest request, ServerCallContext context)
    {
        var entity = await LoadAsync(request.Id, context.CancellationToken)
                     ?? throw GrpcErrors.NotFound($"Розмову #{request.Id} не знайдено");

        if (await db.Calls.Where(c => c.CallId == request.Id).ExecuteDeleteAsync(context.CancellationToken) == 0)
            throw GrpcErrors.NotFound($"Розмову #{request.Id} уже видалено");

        changes.Publish(Proto.EntityKind.Call, Proto.ChangeKind.Deleted, request.Id, Describe(entity));
        return new Empty();
    }

    private Task<Models.Call?> LoadAsync(int id, CancellationToken ct) =>
        db.Calls.AsNoTracking().Include(c => c.Subscriber).Include(c => c.City)
            .FirstOrDefaultAsync(c => c.CallId == id, ct);

    private static string Describe(Models.Call c) =>
        $"розмова {c.Subscriber.LastName} {c.Subscriber.FirstName} → {c.City.CityName}, {c.CallDate:dd.MM.yyyy HH:mm}";

    private async Task ValidateAsync(Proto.Call request, Models.Call entity)
    {
        var errors = GrpcErrors.ValidateAttributes(entity);
        if (request.CallDate is null)
            errors.TryAdd(nameof(Models.Call.CallDate), ["Вкажіть дату розмови"]);
        errors.Merge(await rules.CheckCallAsync(entity));
        if (errors.Count > 0) throw GrpcErrors.Invalid(errors);
    }
}
