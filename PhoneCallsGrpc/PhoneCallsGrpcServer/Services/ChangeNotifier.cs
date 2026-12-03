using System.Collections.Concurrent;
using System.Threading.Channels;
using Google.Protobuf.WellKnownTypes;
using PhoneCalls.Grpc;

namespace PhoneCallsGrpcServer.Services;

/// <summary>
/// Розсилка подій про зміни всім клієнтам, підписаним через ReportService.WatchChanges.
/// Кожен підписник отримує власний канал; повільний клієнт втрачає найстаріші події, а не гальмує інших.
/// </summary>
public class ChangeNotifier
{
    private readonly ConcurrentDictionary<Guid, Channel<ChangeEvent>> _subscribers = new();

    public int SubscribersCount => _subscribers.Count;

    public (Guid Id, ChannelReader<ChangeEvent> Reader) Subscribe()
    {
        var channel = Channel.CreateBounded<ChangeEvent>(new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
        });
        var id = Guid.NewGuid();
        _subscribers[id] = channel;
        return (id, channel.Reader);
    }

    public void Unsubscribe(Guid id)
    {
        if (_subscribers.TryRemove(id, out var channel))
            channel.Writer.TryComplete();
    }

    public void Publish(EntityKind entity, ChangeKind kind, int id, string description)
    {
        var ev = new ChangeEvent
        {
            Entity = entity,
            Kind = kind,
            Id = id,
            Description = description,
            At = Timestamp.FromDateTime(DateTime.UtcNow),
        };
        foreach (var channel in _subscribers.Values)
            channel.Writer.TryWrite(ev);
    }
}
