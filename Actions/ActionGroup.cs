using WInSetupTool.Core.Interfaces;

namespace WInSetupTool.Actions;

public class ActionGroup
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int Order { get; set; }
    public List<ITask> Tasks { get; set; } = new();

    public async Task<ActionGroupResult> ExecuteAsync(IProgress<ActionGroupProgress>? progress = null, CancellationToken cancellationToken = default, Core.Utilities.ProgressTracker? progressTracker = null)
    {
        var result = new ActionGroupResult
        {
            GroupId = Id,
            GroupName = Name,
            TotalTasks = Tasks.Count(t => t.IsEnabled)
        };

        var enabledTasks = Tasks.Where(t => t.IsEnabled).ToList();

        for (int i = 0; i < enabledTasks.Count; i++)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var task = enabledTasks[i];

            // Check if task already completed
            if (progressTracker != null && progressTracker.IsTaskCompleted(task.Id))
            {
                result.CompletedTasks++;
                ReportProgress(progress, task.Id, task.Name, i + 1, enabledTasks.Count, "Already completed", Core.Interfaces.TaskStatus.Completed);
                continue;
            }

            ReportProgress(progress, task.Id, task.Name, i, enabledTasks.Count, "Starting...", Core.Interfaces.TaskStatus.Running);

            var taskProgress = new Progress<TaskProgress>(p =>
            {
                ReportProgress(progress, task.Id, task.Name, i, enabledTasks.Count, p.Message ?? p.CurrentStep, p.Status);
            });

            TaskResult taskResult;

            try
            {
                // Execute with timeout
                var timeout = task.TimeoutSeconds > 0 ? task.TimeoutSeconds : 300; // Default 300 sec
                using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(timeout));
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

                taskResult = await task.ExecuteAsync(taskProgress, linkedCts.Token);

                // Run validation if configured
                if (taskResult.Success && task.Validator != null)
                {
                    var validationContext = new ValidationContext
                    {
                        TaskId = task.Id,
                        ExitCode = taskResult.ExitCode,
                        Output = taskResult.Message,
                        Data = taskResult.Metadata
                    };

                    var validationResult = await task.Validator.ValidateAsync(validationContext);
                    taskResult.ValidationResult = validationResult;

                    if (!validationResult.IsValid)
                    {
                        taskResult.Success = false;
                        taskResult.Error = $"Validation failed: {validationResult.Message}";
                    }
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                taskResult = new TaskResult
                {
                    Success = false,
                    Error = "Task was cancelled by user"
                };
            }
            catch (OperationCanceledException)
            {
                taskResult = new TaskResult
                {
                    Success = false,
                    Error = $"Task timed out after {task.TimeoutSeconds} seconds"
                };
            }

            result.TaskResults.Add(taskResult);

            if (taskResult.Success)
            {
                result.CompletedTasks++;
                var message = taskResult.ValidationResult != null
                    ? $"Completed ({taskResult.ValidationResult.Message})"
                    : "Completed";
                ReportProgress(progress, task.Id, task.Name, i + 1, enabledTasks.Count, message, Core.Interfaces.TaskStatus.Completed);
            }
            else
            {
                result.FailedTasks++;
                result.Errors.Add($"{task.Name}: {taskResult.Error}");
                ReportProgress(progress, task.Id, task.Name, i + 1, enabledTasks.Count, "Failed", Core.Interfaces.TaskStatus.Failed);

                // Stop execution on error
                result.Success = false;
                return result;
            }
        }

        result.Success = result.FailedTasks == 0;
        return result;
    }

    private void ReportProgress(IProgress<ActionGroupProgress>? progress, string taskId, string taskName, int current, int total, string message, Core.Interfaces.TaskStatus status = Core.Interfaces.TaskStatus.Running)
    {
        progress?.Report(new ActionGroupProgress
        {
            TaskId = taskId,
            GroupId = Id,
            GroupName = Name,
            CurrentTask = taskName,
            CompletedTasks = current,
            TotalTasks = total,
            Message = message,
            Status = status
        });
    }
}

public class ActionGroupResult
{
    public string GroupId { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public bool Success { get; set; }
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int FailedTasks { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<TaskResult> TaskResults { get; set; } = new();
}

public class ActionGroupProgress
{
    public string TaskId { get; set; } = string.Empty;
    public string GroupId { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string CurrentTask { get; set; } = string.Empty;
    public int CompletedTasks { get; set; }
    public int TotalTasks { get; set; }
    public string Message { get; set; } = string.Empty;
    public Core.Interfaces.TaskStatus Status { get; set; }
}
