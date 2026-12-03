using Grpc.Core;
using Microsoft.AspNetCore.Components;
using PhoneCalls.Grpc;
using PhoneCallsGrpcClient.Components.Shared;
using PhoneCallsGrpcClient.Services;

namespace PhoneCallsGrpcClient.Components;

/// <summary>
/// Базовий клас сторінок, що працюють з gRPC-сервером:
/// <list type="bullet">
/// <item><see cref="RunAsync"/> виконує виклик і перетворює RpcException на повідомлення або помилки полів форми;</item>
/// <item><see cref="OnServerChangedAsync"/> викликається, коли сервер повідомив про зміну даних (потік WatchChanges).</item>
/// </list>
/// </summary>
public abstract class GrpcPage : ComponentBase, IDisposable
{
    [Inject] protected Notifier Notifier { get; set; } = null!;
    [Inject] protected ChangeFeed ChangeFeed { get; set; } = null!;

    protected override void OnInitialized() => ChangeFeed.Changed += HandleServerChange;

    /// <summary>Перевизначте, щоб оновлювати сторінку, коли дані змінив будь-який клієнт.</summary>
    protected virtual Task OnServerChangedAsync(ChangeEvent change) => Task.CompletedTask;

    /// <summary>
    /// Виконує виклик gRPC. INVALID_ARGUMENT з помилками полів показується у формі (через validator),
    /// інші помилки — повідомленням угорі сторінки. Повертає true, якщо виклик успішний.
    /// </summary>
    protected async Task<bool> RunAsync(Func<Task> action, ServerValidator? validator = null)
    {
        try
        {
            await action();
            return true;
        }
        catch (RpcException ex) when (validator is not null && ex.FieldErrors() is { } errors)
        {
            validator.DisplayErrors(errors);
        }
        catch (RpcException ex)
        {
            Notifier.Error(ex.Describe());
        }
        return false;
    }

    // Подія приходить з фонового потоку — переходимо в контекст синхронізації компонента
    private void HandleServerChange(ChangeEvent change) => _ = InvokeAsync(async () =>
    {
        await RunAsync(() => OnServerChangedAsync(change));
        StateHasChanged();
    });

    public virtual void Dispose()
    {
        ChangeFeed.Changed -= HandleServerChange;
        GC.SuppressFinalize(this);
    }
}
