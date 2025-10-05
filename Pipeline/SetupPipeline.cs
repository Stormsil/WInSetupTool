using System.Diagnostics;
using WInSetupTool.Actions;
using WInSetupTool.Core.Interfaces;

namespace WInSetupTool.Pipeline;

public class SetupPipeline
{
    private readonly List<ActionGroup> _actionGroups = new();
    private CancellationTokenSource? _cancellationTokenSource;

    public void AddActionGroup(ActionGroup group)
    {
        _actionGroups.Add(group);
    }

    public void SortActionGroups()
    {
        _actionGroups.Sort((a, b) => a.Order.CompareTo(b.Order));
    }

    public List<ActionGroup> GetActionGroups() => _actionGroups;

    public async Task<PipelineResult> ExecuteAsync(IProgress<PipelineProgress>? progress = null, Core.Utilities.ProgressTracker? progressTracker = null)
    {
        _cancellationTokenSource = new CancellationTokenSource();
        var sw = Stopwatch.StartNew();

        var result = new PipelineResult
        {
            TotalGroups = _actionGroups.Count(g => g.IsEnabled)
        };

        var enabledGroups = _actionGroups.Where(g => g.IsEnabled).ToList();

        for (int i = 0; i < enabledGroups.Count; i++)
        {
            if (_cancellationTokenSource.Token.IsCancellationRequested)
                break;

            var group = enabledGroups[i];

            ReportProgress(progress, group.Name, i, enabledGroups.Count, $"Starting action group: {group.Name}");

            var groupProgress = new Progress<ActionGroupProgress>(p =>
            {
                var overallProgress = ((i * 100) + (p.CompletedTasks * 100 / Math.Max(p.TotalTasks, 1))) / Math.Max(enabledGroups.Count, 1);
                ReportProgress(progress, group.Name, i, enabledGroups.Count,
                    $"[{p.GroupName}] {p.CurrentTask}: {p.Message}", overallProgress, p.Status, p.TaskId, p.CurrentTask);
            });

            var groupResult = await group.ExecuteAsync(groupProgress, _cancellationTokenSource.Token, progressTracker);

            result.GroupResults.Add(groupResult);
            result.TotalTasks += groupResult.TotalTasks;
            result.CompletedTasks += groupResult.CompletedTasks;
            result.FailedTasks += groupResult.FailedTasks;

            if (groupResult.Success)
            {
                result.CompletedGroups++;
            }
            else
            {
                result.FailedGroups++;
                result.Errors.AddRange(groupResult.Errors);

                // Stop execution on error
                break;
            }
        }

        sw.Stop();
        result.Duration = sw.Elapsed;
        result.Success = result.FailedGroups == 0 && result.FailedTasks == 0;

        ReportProgress(progress, "Pipeline", enabledGroups.Count, enabledGroups.Count,
            result.Success ? "Pipeline completed successfully" : "Pipeline completed with errors", 100,
            result.Success ? Core.Interfaces.TaskStatus.Completed : Core.Interfaces.TaskStatus.Failed);

        return result;
    }

    public void Cancel()
    {
        _cancellationTokenSource?.Cancel();
    }

    private void ReportProgress(IProgress<PipelineProgress>? progress, string currentGroup, int groupIndex, int totalGroups, string message, int? overallPercent = null, Core.Interfaces.TaskStatus status = Core.Interfaces.TaskStatus.Running, string taskId = "", string taskName = "")
    {
        var percent = overallPercent ?? (groupIndex * 100 / Math.Max(totalGroups, 1));

        progress?.Report(new PipelineProgress
        {
            TaskId = taskId,
            TaskName = taskName,
            CurrentGroup = currentGroup,
            CompletedGroups = groupIndex,
            TotalGroups = totalGroups,
            OverallPercent = percent,
            Message = message,
            Status = status
        });
    }
}

public class PipelineResult
{
    public bool Success { get; set; }
    public TimeSpan Duration { get; set; }
    public int TotalGroups { get; set; }
    public int CompletedGroups { get; set; }
    public int FailedGroups { get; set; }
    public int TotalTasks { get; set; }
    public int CompletedTasks { get; set; }
    public int FailedTasks { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<ActionGroupResult> GroupResults { get; set; } = new();
}

public class PipelineProgress
{
    public string TaskId { get; set; } = string.Empty;
    public string TaskName { get; set; } = string.Empty;
    public string CurrentGroup { get; set; } = string.Empty;
    public int CompletedGroups { get; set; }
    public int TotalGroups { get; set; }
    public int OverallPercent { get; set; }
    public string Message { get; set; } = string.Empty;
    public Core.Interfaces.TaskStatus Status { get; set; }
}
