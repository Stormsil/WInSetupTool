using WInSetupTool.Core.Interfaces;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks.Installation;

public class RunConsoleAppTask : BaseTask
{
    private readonly string _name;
    private readonly string _executablePath;
    private readonly string _arguments;
    private readonly int _timeoutMs;

    public override string Id => $"run_{_name}".Replace(" ", "_").ToLower();
    public override string Name => $"Run {_name}";
    public override string Description => $"Run console application: {_executablePath}";
    public override string Category => "Installation";

    public RunConsoleAppTask(string name, string executablePath, string arguments = "", int timeoutMs = 600000)
    {
        _name = name;
        _executablePath = executablePath;
        _arguments = arguments;
        _timeoutMs = timeoutMs;
    }

    protected override async Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        ReportProgress(progress, TaskStatus.Running, 10, $"Checking executable file...");

        if (!FileSystem.FileExists(_executablePath))
        {
            result.Success = false;
            result.Error = $"Executable not found: {_executablePath}";
            return result;
        }

        ReportProgress(progress, TaskStatus.Running, 30, $"Starting {_name}...");

        var processResult = await ProcessRunner.RunAsync(_executablePath, _arguments, runAsAdmin: true, timeoutMs: _timeoutMs);

        ReportProgress(progress, TaskStatus.Running, 80, $"{_name} completed with exit code: {processResult.ExitCode}");

        if (processResult.Success || processResult.ExitCode == 0)
        {
            result.Success = true;
            result.Message = $"{_name} executed successfully";
            result.ExitCode = processResult.ExitCode;
            result.Metadata["exit_code"] = processResult.ExitCode;
            result.Metadata["output"] = processResult.Output;
        }
        else
        {
            result.Success = false;
            result.Error = $"Execution failed with exit code {processResult.ExitCode}: {processResult.Error}";
            result.ExitCode = processResult.ExitCode;
            result.Metadata["exit_code"] = processResult.ExitCode;
            result.Metadata["error"] = processResult.Error;
        }

        return result;
    }

    public override async Task<bool> CanExecuteAsync()
    {
        return await Task.FromResult(FileSystem.FileExists(_executablePath));
    }
}
