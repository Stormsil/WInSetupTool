using System.Diagnostics;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Core.Utilities;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks;

public abstract class BaseTask : ITask
{
    protected readonly PowerShellExecutor PowerShell;
    protected readonly RegistryManager Registry;
    protected readonly FileSystemManager FileSystem;
    protected readonly ProcessRunner ProcessRunner;

    public abstract string Id { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract string Category { get; }
    public bool IsEnabled { get; set; } = true;
    public virtual List<string> Dependencies { get; } = new();
    public int TimeoutSeconds { get; set; } = 300;
    public ITaskValidator? Validator { get; set; }

    protected BaseTask()
    {
        PowerShell = new PowerShellExecutor();
        Registry = new RegistryManager();
        FileSystem = new FileSystemManager();
        ProcessRunner = new ProcessRunner();
    }

    public async Task<TaskResult> ExecuteAsync(IProgress<TaskProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        var result = new TaskResult();

        try
        {
            ReportProgress(progress, TaskStatus.Running, 0, "Starting task...");

            if (!await CanExecuteAsync())
            {
                result.Success = false;
                result.Message = "Task prerequisites not met";
                ReportProgress(progress, TaskStatus.Skipped, 100, "Task skipped");
                return result;
            }

            result = await ExecuteInternalAsync(progress, cancellationToken);
            result.Duration = sw.Elapsed;

            if (result.Success)
            {
                ReportProgress(progress, TaskStatus.Completed, 100, "Task completed successfully");
            }
            else
            {
                ReportProgress(progress, TaskStatus.Failed, 100, result.Error ?? "Task failed");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            result.Duration = sw.Elapsed;
            ReportProgress(progress, TaskStatus.Failed, 100, $"Exception: {ex.Message}");
        }

        return result;
    }

    protected abstract Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken);

    public virtual Task<bool> CanExecuteAsync()
    {
        return Task.FromResult(true);
    }

    public virtual Task<bool> RollbackAsync()
    {
        return Task.FromResult(true);
    }

    protected void ReportProgress(IProgress<TaskProgress>? progress, Core.Interfaces.TaskStatus status, int percent, string message, string? step = null)
    {
        progress?.Report(new TaskProgress
        {
            TaskId = Id,
            TaskName = Name,
            Status = status,
            PercentComplete = percent,
            CurrentStep = step ?? message,
            Message = message
        });
    }
}
