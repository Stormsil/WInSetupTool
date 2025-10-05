using WInSetupTool.Core.Interfaces;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks.PowerShell;

public class RunPowerShellScriptTask : BaseTask
{
    private readonly string _script;
    private readonly bool _requiresAdmin;
    private readonly string _taskId;
    private readonly string _taskName;

    public override string Id => _taskId;
    public override string Name => _taskName;
    public override string Description => $"Execute PowerShell: {_script.Substring(0, Math.Min(50, _script.Length))}...";
    public override string Category => "PowerShell";

    public RunPowerShellScriptTask(string taskId, string taskName, string script, bool requiresAdmin = false)
    {
        _taskId = taskId;
        _taskName = taskName;
        _script = script;
        _requiresAdmin = requiresAdmin;
    }

    protected override async Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        ReportProgress(progress, TaskStatus.Running, 20, "Preparing PowerShell script...");

        var psResult = await PowerShell.ExecuteAsync(_script, _requiresAdmin);

        if (psResult.Success)
        {
            result.Success = true;
            result.Message = "PowerShell script executed successfully";
            result.Metadata["output"] = psResult.Output;
            result.ExitCode = psResult.ExitCode ?? 0;
        }
        else
        {
            result.Success = false;
            result.Error = psResult.Error;
            result.Metadata["output"] = psResult.Output;
            result.ExitCode = psResult.ExitCode ?? 1;
        }

        return result;
    }
}
