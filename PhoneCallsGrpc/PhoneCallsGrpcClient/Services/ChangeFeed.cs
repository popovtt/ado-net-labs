using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using PhoneCalls.Grpc;

namespace PhoneCallsGrpcClient.Services;

/// <summary>
/// Фонова підписка на потік ReportService.WatchChanges (gRPC server streaming).
/// Одна на весь клієнтський застосунок; сторінки підписуються на подію <see cref="Changed"/>
/// і перезавантажують дані, коли будь-хто змінив їх на сервері. Якщо з'єднання обірвалося — перепідключається.
/// </summary>
public class ChangeFeed(ReportService.ReportServiceClient client, ILogger<ChangeFeed> log) : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(3);

    public bool Connected { get; private set; }
    public ChangeEvent? LastChange { get; private set; }

    /// <summary>Змінився стан з'єднання або надійшла нова подія.</summary>
    public event Action? StatusChanged;

    /// <summary>Надійшла подія про зміну даних (викликається у фоновому потоці).</summary>
    public event Action<ChangeEvent>? Changed;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var call = client.WatchChanges(new Empty(), cancellationToken: stoppingToken);
                await call.ResponseHeadersAsync;   // сервер одразу надсилає заголовки — підписка активна
                SetConnected(true);
                log.LogInformation("Підписано на зміни gRPC-сервера");

                await foreach (var ev in call.ResponseStream.ReadAllAsync(stoppingToken))
                {
                    LastChange = ev;
                    Changed?.Invoke(ev);
                    StatusChanged?.Invoke();
                }
            }
            catch (Exception) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (RpcException ex)
            {
                log.LogWarning("Потік змін недоступний: {Status}", ex.Status.StatusCode);
            }

            SetConnected(false);
            try { await Task.Delay(RetryDelay, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private void SetConnected(bool value)
    {
        if (Connected == value) return;
        Connected = value;
        StatusChanged?.Invoke();
    }
}
