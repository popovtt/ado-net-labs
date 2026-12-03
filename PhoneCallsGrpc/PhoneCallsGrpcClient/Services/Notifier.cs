namespace PhoneCallsGrpcClient.Services;

/// <summary>
/// Повідомлення для користувача («Абонента додано», «Не можна видалити…»).
/// Сервіс scoped — один на з'єднання (circuit), тому повідомлення переживає перехід між сторінками.
/// Компонент <c>Alerts</c> у макеті підписаний на подію <see cref="Changed"/>.
/// </summary>
public class Notifier
{
    public string? Message { get; private set; }
    public bool IsError { get; private set; }

    public event Action? Changed;

    public void Success(string message) => Set(message, false);
    public void Error(string message) => Set(message, true);
    public void Clear() => Set(null, false);

    private void Set(string? message, bool isError)
    {
        Message = message;
        IsError = isError;
        Changed?.Invoke();
    }
}
