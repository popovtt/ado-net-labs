using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.EntityFrameworkCore;
using PhoneCallsGrpcServer.Data;
using Proto = PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>Підсумки для головної сторінки та потік сповіщень про зміни (server streaming).</summary>
public class ReportGrpcService(PhoneCallsContext db, ChangeNotifier changes, ILogger<ReportGrpcService> log)
    : Proto.ReportService.ReportServiceBase
{
    public override async Task<Proto.Summary> GetSummary(Empty request, ServerCallContext context)
    {
        var rows = await db.Subscribers.AsNoTracking()
            .Select(s => new
            {
                s.SubscriberId,
                Name = s.LastName + " " + s.FirstName + (s.MiddleName != null ? " " + s.MiddleName : ""),
                s.PhoneNumber,
                Calls = s.Calls.Count(),
                Cities = s.Calls.Select(c => c.CityId).Distinct().Count(),
                Minutes = s.Calls.Sum(c => c.DurationMin),
                Total = s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute),
            })
            .ToListAsync(context.CancellationToken);

        var summary = new Proto.Summary
        {
            SubscribersCount = rows.Count,
            CitiesCount = await db.Cities.CountAsync(context.CancellationToken),
            CallsCount = rows.Sum(r => r.Calls),
            TotalCost = rows.Sum(r => r.Total),
        };
        summary.Rows.AddRange(rows
            .OrderByDescending(r => r.Total).ThenBy(r => r.Name)
            .Select(r => new Proto.ReportRow
            {
                SubscriberId = r.SubscriberId,
                Subscriber = r.Name,
                Phone = r.PhoneNumber,
                Calls = r.Calls,
                Cities = r.Cities,
                Minutes = r.Minutes,
                Total = r.Total,
            }));
        return summary;
    }

    public override async Task WatchChanges(Empty request, IServerStreamWriter<Proto.ChangeEvent> responseStream,
                                            ServerCallContext context)
    {
        var (id, reader) = changes.Subscribe();
        log.LogInformation("Клієнт {Peer} підписався на зміни (усього: {Count})", context.Peer, changes.SubscribersCount);
        try
        {
            // Одразу надсилаємо заголовки, щоб клієнт знав, що підписка активна
            await context.WriteResponseHeadersAsync([]);
            await foreach (var ev in reader.ReadAllAsync(context.CancellationToken))
                await responseStream.WriteAsync(ev, context.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            // клієнт закрив з'єднання
        }
        finally
        {
            changes.Unsubscribe(id);
            log.LogInformation("Клієнт {Peer} відписався від змін", context.Peer);
        }
    }
}
