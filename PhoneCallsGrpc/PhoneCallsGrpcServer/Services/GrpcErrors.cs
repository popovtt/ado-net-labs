using System.ComponentModel.DataAnnotations;
using Google.Protobuf.WellKnownTypes;
using Google.Rpc;
using Grpc.Core;
using Status = Google.Rpc.Status;

namespace PhoneCallsGrpcServer.Services;

/// <summary>
/// Помилки gRPC. Для помилок валідації використовується «розширена модель помилок» Google (google.rpc.Status):
/// у трейлері відповіді передається BadRequest зі списком полів і повідомлень, тож клієнт може
/// показати кожну помилку біля свого поля форми.
/// </summary>
public static class GrpcErrors
{
    public static RpcException NotFound(string message) =>
        new(new Grpc.Core.Status(StatusCode.NotFound, message));

    public static RpcException FailedPrecondition(string message) =>
        new(new Grpc.Core.Status(StatusCode.FailedPrecondition, message));

    /// <summary>INVALID_ARGUMENT + google.rpc.BadRequest (ключ — ім'я поля, напр. "PhoneNumber").</summary>
    public static RpcException Invalid(Dictionary<string, List<string>> errors)
    {
        var badRequest = new BadRequest();
        foreach (var (field, messages) in errors)
            foreach (var message in messages)
                badRequest.FieldViolations.Add(new BadRequest.Types.FieldViolation { Field = field, Description = message });

        var status = new Status
        {
            Code = (int)Code.InvalidArgument,
            Message = "Дані не пройшли перевірку",
            Details = { Any.Pack(badRequest) },
        };
        return status.ToRpcException();
    }

    /// <summary>Перевіряє атрибути валідації сутності ([Required], [Range], ...).</summary>
    public static Dictionary<string, List<string>> ValidateAttributes(object entity)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true);

        var errors = new Dictionary<string, List<string>>();
        foreach (var r in results)
            foreach (var member in r.MemberNames.DefaultIfEmpty(""))
            {
                if (!errors.TryGetValue(member, out var list)) errors[member] = list = [];
                list.Add(r.ErrorMessage ?? "Недійсне значення");
            }
        return errors;
    }

    /// <summary>Додає помилки бізнес-правил до полів, у яких ще немає помилок атрибутів.</summary>
    public static Dictionary<string, List<string>> Merge(this Dictionary<string, List<string>> errors,
                                                        Dictionary<string, List<string>> more)
    {
        foreach (var (field, list) in more)
            errors.TryAdd(field, list);
        return errors;
    }
}
