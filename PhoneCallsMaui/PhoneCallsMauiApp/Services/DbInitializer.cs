using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;

namespace PhoneCallsMauiApp.Services;

/// <summary>
/// Створює базу з початковими даними ЛР №1 під час першого звернення.
/// Виконується один раз у фоновому потоці, щоб не блокувати інтерфейс; усі моделі представлень
/// чекають на <see cref="EnsureCreatedAsync"/> перед запитами.
/// </summary>
public class DbInitializer(IDbContextFactory<PhoneCallsContext> dbFactory)
{
    private readonly object _lock = new();
    private Task? _init;

    public Task EnsureCreatedAsync()
    {
        lock (_lock)
        {
            // Якщо попередня спроба впала (напр., LocalDB не запущено), наступне звернення спробує знову
            if (_init is null || _init.IsFaulted)
                _init = Task.Run(async () =>
                {
                    await using var db = await dbFactory.CreateDbContextAsync();
                    await db.Database.EnsureCreatedAsync();
                });
            return _init;
        }
    }

    /// <summary>Видаляє базу й створює її заново з початковими даними.</summary>
    public async Task RecreateAsync()
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        lock (_lock) _init = Task.CompletedTask;
    }
}
