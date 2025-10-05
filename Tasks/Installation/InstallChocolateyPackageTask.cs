using WInSetupTool.Core.Interfaces;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks.Installation;

public class InstallChocolateyPackageTask : BaseTask
{
    private readonly string _packageName;
    private readonly string? _version;

    public override string Id => $"choco_install_{_packageName}".Replace(" ", "_").ToLower();
    public override string Name => $"Install {_packageName} via Chocolatey";
    public override string Description => $"Install Chocolatey package: {_packageName}" + (_version != null ? $" v{_version}" : "");
    public override string Category => "Installation";

    public override List<string> Dependencies => new() { "install_chocolatey" };

    public InstallChocolateyPackageTask(string packageName, string? version = null)
    {
        _packageName = packageName;
        _version = version;
    }

    protected override async Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        ReportProgress(progress, TaskStatus.Running, 20, "Checking if package is already installed...");

        var checkScript = $"choco list --local-only --exact {_packageName}";
        var checkResult = await ProcessRunner.RunAsync("powershell.exe", $"-NoProfile -Command \"{checkScript}\"");

        if (checkResult.Output.Contains(_packageName))
        {
            result.Success = true;
            result.Message = $"{_packageName} is already installed";
            return result;
        }

        ReportProgress(progress, TaskStatus.Running, 40, $"Installing {_packageName}...");

        var installCmd = _version != null
            ? $"choco install {_packageName} --version={_version} -y"
            : $"choco install {_packageName} -y";

        var installResult = await ProcessRunner.RunAsync("powershell.exe",
            $"-NoProfile -Command \"{installCmd}\"",
            runAsAdmin: true,
            timeoutMs: 600000);

        if (installResult.Success || installResult.ExitCode == 0)
        {
            result.Success = true;
            result.Message = $"{_packageName} installed via Chocolatey";
        }
        else
        {
            result.Success = false;
            result.Error = $"Chocolatey install failed: {installResult.Error}";
        }

        return result;
    }

    public override async Task<bool> CanExecuteAsync()
    {
        var checkChoco = await ProcessRunner.RunAsync("powershell.exe", "-NoProfile -Command \"Get-Command choco\"");
        return checkChoco.Success;
    }
}
