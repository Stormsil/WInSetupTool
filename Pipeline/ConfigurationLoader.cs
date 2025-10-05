using System.IO;
using System.Text.Json;
using WInSetupTool.Actions;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;
using WInSetupTool.Tasks.Installation;
using WInSetupTool.Tasks.PowerShell;
using WInSetupTool.Tasks.Registry;

namespace WInSetupTool.Pipeline;

public static class JsonElementExtensions
{
    public static string GetStringOrDefault(this JsonElement element, string defaultValue = "")
    {
        return element.ValueKind == JsonValueKind.String ? element.GetString() ?? defaultValue : defaultValue;
    }

    public static bool GetBoolOrDefault(this JsonElement element, bool defaultValue = false)
    {
        return element.ValueKind == JsonValueKind.True || element.ValueKind == JsonValueKind.False ? element.GetBoolean() : defaultValue;
    }

    public static int GetInt32OrDefault(this JsonElement element, int defaultValue = 0)
    {
        return element.ValueKind == JsonValueKind.Number ? element.GetInt32() : defaultValue;
    }
}

public class ConfigurationLoader
{
    public async Task<SetupConfiguration?> LoadConfigurationAsync(string configPath)
    {
        try
        {
            var json = await File.ReadAllTextAsync(configPath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            };

            return JsonSerializer.Deserialize<SetupConfiguration>(json, options);
        }
        catch
        {
            return null;
        }
    }

    public SetupPipeline BuildPipeline(SetupConfiguration config)
    {
        var pipeline = new SetupPipeline();

        foreach (var groupConfig in config.ActionGroups.OrderBy(g => g.Order))
        {
            var actionGroup = new ActionGroup
            {
                Id = groupConfig.Id,
                Name = groupConfig.Name,
                Description = groupConfig.Description,
                IsEnabled = groupConfig.Enabled,
                Order = groupConfig.Order
            };

            foreach (var taskConfig in groupConfig.Tasks)
            {
                var task = CreateTask(taskConfig, config.Settings);
                if (task != null)
                {
                    task.IsEnabled = taskConfig.Enabled;
                    task.TimeoutSeconds = taskConfig.Timeout ?? 300;
                    task.Validator = Core.Validation.TaskValidatorFactory.CreateValidator(taskConfig.Validation);
                    actionGroup.Tasks.Add(task);
                }
            }

            pipeline.AddActionGroup(actionGroup);
        }

        pipeline.SortActionGroups();
        return pipeline;
    }

    private ITask? CreateTask(TaskConfig taskConfig, SetupSettings settings)
    {
        var parameters = taskConfig.Parameters ?? new Dictionary<string, JsonElement>();

        return taskConfig.Type.ToLower() switch
        {
            "registry_set" => CreateRegistrySetTask(taskConfig, parameters),
            "powershell" => CreatePowerShellTask(taskConfig, parameters),
            "install_program" => CreateInstallProgramTask(taskConfig, parameters, settings),
            "install_chocolatey_package" => CreateChocolateyPackageTask(taskConfig, parameters),
            "run_console_app" => CreateRunConsoleAppTask(taskConfig, parameters, settings),
            _ => null
        };
    }

    private ITask? CreateRegistrySetTask(TaskConfig config, Dictionary<string, JsonElement> parameters)
    {
        if (!parameters.TryGetValue("key_path", out var keyPath) ||
            !parameters.TryGetValue("value_name", out var valueName) ||
            !parameters.TryGetValue("value", out var value))
            return null;

        var valueKind = parameters.TryGetValue("value_kind", out var kind) ? kind.GetStringOrDefault("String") : "String";

        object valueObj = value.ValueKind switch
        {
            JsonValueKind.Number => value.GetInt32(),
            JsonValueKind.String => value.GetString() ?? string.Empty,
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => value.GetString() ?? string.Empty
        };

        return new SetRegistryValueTask(
            keyPath.GetStringOrDefault(),
            valueName.GetStringOrDefault(),
            valueObj,
            valueKind
        );
    }

    private ITask? CreatePowerShellTask(TaskConfig config, Dictionary<string, JsonElement> parameters)
    {
        if (!parameters.TryGetValue("script", out var script))
            return null;

        var requiresAdmin = parameters.TryGetValue("requires_admin", out var admin) && admin.GetBoolOrDefault(false);
        var taskId = config.Id ?? $"ps_{Guid.NewGuid():N}";
        var taskName = config.Name ?? "PowerShell Script";

        return new RunPowerShellScriptTask(taskId, taskName, script.GetStringOrDefault(), requiresAdmin);
    }

    private ITask? CreateInstallProgramTask(TaskConfig config, Dictionary<string, JsonElement> parameters, SetupSettings settings)
    {
        if (!parameters.TryGetValue("name", out var name) ||
            !parameters.TryGetValue("installer", out var installer))
            return null;

        var installerPath = Path.Combine(settings.InstallerBasePath, installer.GetStringOrDefault());
        var args = parameters.TryGetValue("args", out var arguments) ? arguments.GetStringOrDefault("/S") : "/S";
        var timeout = parameters.TryGetValue("timeout", out var timeoutObj) ? timeoutObj.GetInt32OrDefault(600000) : 600000;

        return new InstallProgramTask(
            name.GetStringOrDefault(),
            installerPath,
            args,
            timeout
        );
    }

    private ITask? CreateChocolateyPackageTask(TaskConfig config, Dictionary<string, JsonElement> parameters)
    {
        if (!parameters.TryGetValue("package", out var package))
            return null;

        var version = parameters.TryGetValue("version", out var ver) ? ver.GetStringOrDefault() : null;

        return new InstallChocolateyPackageTask(package.GetStringOrDefault(), version);
    }

    private ITask? CreateRunConsoleAppTask(TaskConfig config, Dictionary<string, JsonElement> parameters, SetupSettings settings)
    {
        if (!parameters.TryGetValue("name", out var name) ||
            !parameters.TryGetValue("executable_path", out var execPath))
            return null;

        var executablePath = execPath.GetStringOrDefault();

        // If path is relative, combine with application base directory
        if (!Path.IsPathRooted(executablePath))
        {
            var basePath = settings.InstallerBasePath;

            // If base path is relative, resolve it from application directory
            if (!Path.IsPathRooted(basePath))
            {
                basePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, basePath);
            }

            executablePath = Path.Combine(basePath, executablePath);
        }

        // Normalize path
        executablePath = Path.GetFullPath(executablePath);

        var args = parameters.TryGetValue("arguments", out var arguments) ? arguments.GetStringOrDefault() : "";
        var timeout = parameters.TryGetValue("timeout", out var timeoutObj) ? timeoutObj.GetInt32OrDefault(600000) : 600000;

        return new RunConsoleAppTask(
            name.GetStringOrDefault(),
            executablePath,
            args,
            timeout
        );
    }
}
