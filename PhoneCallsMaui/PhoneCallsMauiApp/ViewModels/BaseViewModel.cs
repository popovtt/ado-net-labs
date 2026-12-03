using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using PhoneCallsMauiApp.Data;
using PhoneCallsMauiApp.Services;

namespace PhoneCallsMauiApp.ViewModels;

/// <summary>
/// Спільна основа моделей представлень: доступ до БД, індикатор зайнятості
/// та єдина обробка помилок (замість аварійного завершення — зрозуміле повідомлення).
/// </summary>
public abstract partial class BaseViewModel(ServiceBag services) : ObservableObject
{
    protected readonly Dialogs Dialogs = services.Dialogs;

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    /// <summary>Короткоживучий контекст EF Core на одну операцію (DbContext не потокобезпечний).</summary>
    protected async Task<PhoneCallsContext> OpenDbAsync()
    {
        await services.DbInitializer.EnsureCreatedAsync();
        return await services.DbFactory.CreateDbContextAsync();
    }

    /// <summary>Виконує дію з індикатором зайнятості; помилки показує у діалозі.</summary>
    protected async Task RunAsync(Func<Task> action)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            await Dialogs.AlertAsync("Помилка", Describe(ex));
        }
        finally
        {
            IsBusy = false;
        }
    }

    protected static string Describe(Exception ex) => ex switch
    {
        DbUpdateConcurrencyException =>
            "Запис уже змінив або видалив інший користувач. Оновіть список і спробуйте ще раз.",
        DbUpdateException { InnerException: SqlException { Number: 547 } } =>
            "Операцію відхилено: є пов'язані записи (розмови).",
        DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 } } =>
            "Такий запис уже існує (порушено унікальність).",
        SqlException { Number: -1 or 2 or 53 or -2 } or SqlException { Class: 20 } =>
            "Не вдалося підключитися до SQL Server LocalDB. Перевірте, що його встановлено " +
            "(команда «sqllocaldb info»).\n\n" + ex.Message,
        _ => ex.GetBaseException().Message,
    };

    protected static Task GoBackAsync() => Shell.Current.GoToAsync("..");
}

/// <summary>Залежності, спільні для всіх моделей представлень (щоб не перелічувати їх у кожному конструкторі).</summary>
public record ServiceBag(IDbContextFactory<PhoneCallsContext> DbFactory, DbInitializer DbInitializer, Dialogs Dialogs);
