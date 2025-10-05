namespace WInSetupTool.Core.Interfaces;

public interface ITask
{
    string Id { get; }
    string Name { get; }
    string Description { get; }
    string Category { get; }
    bool IsEnabled { get; set; }
    List<string> Dependencies { get; }
    int TimeoutSeconds { get; set; } // Timeout in seconds
    ITaskValidator? Validator { get; set; } // Validator for task result

    Task<TaskResult> ExecuteAsync(IProgress<TaskProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<bool> CanExecuteAsync();
    Task<bool> RollbackAsync();
}

public class TaskResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Error { get; set; }
    public TimeSpan Duration { get; set; }
    public Dictionary<string, object> Metadata { get; set; } = new();
    public ValidationResult? ValidationResult { get; set; }
    public int? ExitCode { get; set; }
}

public class TaskProgress
{
    public string TaskId { get; set; } = string.Empty;
    public string TaskName { get; set; } = string.Empty;
    public TaskStatus Status { get; set; }
    public int PercentComplete { get; set; }
    public string CurrentStep { get; set; } = string.Empty;
    public string? Message { get; set; }
}

public enum TaskStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Skipped,
    RolledBack
}
