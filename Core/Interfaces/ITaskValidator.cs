namespace WInSetupTool.Core.Interfaces;

/// <summary>
/// Интерфейс для валидации результатов выполнения задачи
/// </summary>
public interface ITaskValidator
{
    /// <summary>
    /// Проверяет успешность выполнения задачи
    /// </summary>
    /// <param name="context">Контекст выполнения задачи</param>
    /// <returns>True если задача выполнена успешно, иначе False</returns>
    Task<ValidationResult> ValidateAsync(ValidationContext context);
}

/// <summary>
/// Результат валидации
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;

    public static ValidationResult Success(string message = "Validation passed")
        => new() { IsValid = true, Message = message };

    public static ValidationResult Failure(string message)
        => new() { IsValid = false, Message = message };
}

/// <summary>
/// Контекст для валидации
/// </summary>
public class ValidationContext
{
    public string TaskId { get; set; } = string.Empty;
    public Dictionary<string, object> Data { get; set; } = new();
    public int? ExitCode { get; set; }
    public string Output { get; set; } = string.Empty;
}
