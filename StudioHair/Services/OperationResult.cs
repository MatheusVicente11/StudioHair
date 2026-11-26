namespace StudioHair.Services;

/// <summary>
/// Resultado de uma operação de negócio, com mensagem de erro explicativa quando falha.
/// </summary>
public record OperationResult(bool Succeeded, string? ErrorMessage = null, bool IsNotFound = false)
{
    public static OperationResult Ok() => new(true);

    public static OperationResult Fail(string message) => new(false, message);

    public static OperationResult NotFound(string message = "Agendamento não encontrado.") => new(false, message, true);
}

/// <summary>
/// Resultado de uma operação que produz um valor.
/// </summary>
public sealed record OperationResult<T>(bool Succeeded, T? Value, string? ErrorMessage = null, bool IsNotFound = false)
{
    public static OperationResult<T> Ok(T value) => new(true, value);

    public static OperationResult<T> Fail(string message) => new(false, default, message);
}

/// <summary>
/// Resultado de uma validação de horário.
/// </summary>
public sealed record ScheduleCheck(bool IsValid, string? ErrorMessage = null)
{
    public static readonly ScheduleCheck Valid = new(true);

    public static ScheduleCheck Invalid(string message) => new(false, message);
}
