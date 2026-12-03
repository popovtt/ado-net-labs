namespace PhoneCalls.Grpc;

/// <summary>
/// Доповнення до згенерованого з phonecalls.proto типу DecimalValue:
/// неявні перетворення decimal ⇄ DecimalValue (units — ціла частина, nanos — мільярдні частки).
/// Файл підключено і до сервера, і до клієнта.
/// </summary>
public partial class DecimalValue
{
    private const decimal NanoFactor = 1_000_000_000m;

    public DecimalValue(long units, int nanos)
    {
        Units = units;
        Nanos = nanos;
    }

    public static implicit operator decimal(DecimalValue? value) =>
        value is null ? 0m : value.Units + value.Nanos / NanoFactor;

    public static implicit operator DecimalValue(decimal value)
    {
        var units = decimal.ToInt64(decimal.Truncate(value));
        var nanos = decimal.ToInt32((value - units) * NanoFactor);
        return new DecimalValue(units, nanos);
    }
}
