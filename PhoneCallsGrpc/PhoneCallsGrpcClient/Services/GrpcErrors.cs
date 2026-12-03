using Google.Rpc;
using Grpc.Core;

namespace PhoneCallsGrpcClient.Services;

/// <summary>Розбір помилок, які повертає gRPC-сервер.</summary>
public static class GrpcErrors
{
    /// <summary>
    /// Помилки полів з розширеної моделі помилок (google.rpc.Status → BadRequest), або null,
    /// якщо сервер їх не передав.
    /// </summary>
    public static Dictionary<string, List<string>>? FieldErrors(this RpcException ex)
    {
        var badRequest = ex.GetRpcStatus()?.GetDetail<BadRequest>();
        if (badRequest is null || badRequest.FieldViolations.Count == 0) return null;

        return badRequest.FieldViolations
            .GroupBy(v => v.Field)
            .ToDictionary(g => g.Key, g => g.Select(v => v.Description).ToList());
    }

    /// <summary>Зрозуміле користувачеві повідомлення за кодом статусу gRPC.</summary>
    public static string Describe(this RpcException ex) => ex.StatusCode switch
    {
        StatusCode.Unavailable => "gRPC-сервер недоступний. Переконайтеся, що PhoneCallsGrpcServer запущено.",
        StatusCode.DeadlineExceeded => "Сервер не відповів вчасно. Спробуйте ще раз.",
        StatusCode.NotFound or StatusCode.FailedPrecondition or StatusCode.InvalidArgument => ex.Status.Detail,
        _ => $"Помилка gRPC ({ex.StatusCode}): {ex.Status.Detail}",
    };
}
