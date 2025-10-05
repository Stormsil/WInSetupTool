using WInSetupTool.Core.Interfaces;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks.Installation;

public class InstallProgramTask : BaseTask
{
    private readonly string _name;
    private readonly string _installerPath;
    private readonly string _arguments;
    private readonly int _timeoutMs;

    public override string Id => $"install_{_name}".Replace(" ", "_").ToLower();
    public override string Name => $"Install {_name}";
    public override string Description => $"Install {_name} from {_installerPath}";
    public override string Category => "Installation";

    public InstallProgramTask(string name, string installerPath, string arguments = "/S", int timeoutMs = 600000)
    {
        _name = name;
        _installerPath = installerPath;
        _arguments = arguments;
        _timeoutMs = timeoutMs;
    }

    protected override async Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        ReportProgress(progress, TaskStatus.Running, 10, $"Checking installer file...");

        if (!FileSystem.FileExists(_installerPath))
        {
            result.Success = false;
            result.Error = $"Installer not found: {_installerPath}";
            return result;
        }

        ReportProgress(progress, TaskStatus.Running, 30, $"Starting installation...");

        var processResult = await ProcessRunner.RunAsync(_installerPath, _arguments, runAsAdmin: true, timeoutMs: _timeoutMs);

        if (processResult.Success || processResult.ExitCode == 0)
        {
            result.Success = true;
            result.Message = $"{_name} installed successfully";
            result.Metadata["exit_code"] = processResult.ExitCode;
        }
        else
        {
            result.Success = false;
            result.Error = $"Installation failed with exit code {processResult.ExitCode}: {processResult.Error}";
            result.Metadata["exit_code"] = processResult.ExitCode;
            result.Metadata["error"] = processResult.Error;
        }

        return result;
    }

    public override async Task<bool> CanExecuteAsync()
    {
        return await Task.FromResult(FileSystem.FileExists(_installerPath));
    }
}
