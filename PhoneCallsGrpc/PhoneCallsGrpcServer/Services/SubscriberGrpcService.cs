using System.Data.Common;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using PhoneCallsGrpcServer.Data;
using Proto = PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>gRPC-сервіс CRUD для абонентів.</summary>
public class SubscriberGrpcService(PhoneCallsContext db, DataRules rules, ChangeNotifier changes)
    : Proto.SubscriberService.SubscriberServiceBase
{
    public override async Task<Proto.SubscriberList> List(Proto.ListSubscribersRequest request, ServerCallContext context)
    {
        var query = db.Subscribers.AsNoTracking();

        var s = request.Search.Trim();
        if (s.Length > 0)
            query = query.Where(x => x.LastName.Contains(s) || x.FirstName.Contains(s) ||
                                     (x.MiddleName != null && x.MiddleName.Contains(s)) ||
                                     x.PhoneNumber.Contains(s) || x.Street.Contains(s));

        var rows = await query
            .OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .Select(x => new { Subscriber = x, Calls = x.Calls.Count() })
            .ToListAsync(context.CancellationToken);

        var result = new Proto.SubscriberList();
        result.Items.AddRange(rows.Select(r => r.Subscriber.ToProto(r.Calls)));
        return result;
    }

    public override async Task<Proto.Subscriber> Get(Proto.IdRequest request, ServerCallContext context)
    {
        var row = await db.Subscribers.AsNoTracking()
            .Where(x => x.SubscriberId == request.Id)
            .Select(x => new { Subscriber = x, Calls = x.Calls.Count() })
            .FirstOrDefaultAsync(context.CancellationToken);

        return row?.Subscriber.ToProto(row.Calls) ?? throw GrpcErrors.NotFound($"Абонента #{request.Id} не знайдено");
    }

    public override async Task<Proto.Subscriber> Create(Proto.Subscriber request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        entity.SubscriberId = 0;
        await ValidateAsync(entity);

        db.Subscribers.Add(entity);
        await db.SaveChangesAsync(context.CancellationToken);

        changes.Publish(Proto.EntityKind.Subscriber, Proto.ChangeKind.Created, entity.SubscriberId, $"абонент {entity.FullName}");
        return entity.ToProto();
    }

    public override async Task<Proto.Subscriber> Update(Proto.Subscriber request, ServerCallContext context)
    {
        var entity = request.ToEntity();
        if (!await db.Subscribers.AnyAsync(x => x.SubscriberId == entity.SubscriberId, context.CancellationToken))
            throw GrpcErrors.NotFound($"Абонента #{entity.SubscriberId} не знайдено");
        await ValidateAsync(entity);

        db.Subscribers.Update(entity);
        try
        {
            await db.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw GrpcErrors.NotFound($"Абонента #{entity.SubscriberId} уже видалено");
        }

        changes.Publish(Proto.EntityKind.Subscriber, Proto.ChangeKind.Updated, entity.SubscriberId, $"абонент {entity.FullName}");
        var calls = await db.Calls.CountAsync(c => c.SubscriberId == entity.SubscriberId, context.CancellationToken);
        return entity.ToProto(calls);
    }

    public override async Task<Empty> Delete(Proto.IdRequest request, ServerCallContext context)
    {
        var entity = await db.Subscribers.AsNoTracking().FirstOrDefaultAsync(x => x.SubscriberId == request.Id, context.CancellationToken)
                     ?? throw GrpcErrors.NotFound($"Абонента #{request.Id} не знайдено");

        if (await rules.WhyCannotDeleteSubscriberAsync(request.Id) is { } reason)
            throw GrpcErrors.FailedPrecondition(reason);

        try
        {
            if (await db.Subscribers.Where(x => x.SubscriberId == request.Id).ExecuteDeleteAsync(context.CancellationToken) == 0)
                throw GrpcErrors.NotFound($"Абонента #{request.Id} уже видалено");
        }
        catch (DbException)
        {
            // Розмову додали між перевіркою і видаленням — спрацювало обмеження зовнішнього ключа
            throw GrpcErrors.FailedPrecondition("Не можна видалити абонента, у якого є розмови.");
        }

        changes.Publish(Proto.EntityKind.Subscriber, Proto.ChangeKind.Deleted, request.Id, $"абонент {entity.FullName}");
        return new Empty();
    }

    private async Task ValidateAsync(Models.Subscriber entity)
    {
        var errors = GrpcErrors.ValidateAttributes(entity).Merge(await rules.CheckSubscriberAsync(entity));
        if (errors.Count > 0) throw GrpcErrors.Invalid(errors);
    }
}
