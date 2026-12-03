using System.Globalization;

namespace PhoneCallsMauiApp.Converters;

/// <summary>true, якщо рядок не порожній (показ підпису з помилкою лише коли вона є).</summary>
public class HasTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        !string.IsNullOrEmpty(value as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>Зелений фон для абонентів, які дзвонили щонайменше у два різні міста.</summary>
public class MultiCityBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is int cities && cities >= 2
            ? (Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#1E4D2B") : Color.FromArgb("#D1E7DD"))
            : Colors.Transparent;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
