using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

public static class TaskValidatorFactory
{
    public static ITaskValidator? CreateValidator(ValidationConfig? config)
    {
        if (config == null) return null;

        return config.Type.ToLower() switch
        {
            "file_exists" => new FileExistsValidator(config),
            "registry_value" => new RegistryValueValidator(config),
            "exit_code" => new ExitCodeValidator(config),
            "file_content" => new FileContentValidator(config),
            "program_installed" => new ProgramInstalledValidator(config),
            "internet_connection" => CreateInternetConnectionValidator(config),
            "none" => null,
            _ => null
        };
    }

    private static ITaskValidator CreateInternetConnectionValidator(ValidationConfig config)
    {
        var timeoutSeconds = 60;
        var retryIntervalMs = 2000;
        var testHost = "8.8.8.8";

        if (config.Parameters != null)
        {
            if (config.Parameters.TryGetValue("timeout_seconds", out var timeoutValue))
            {
                timeoutSeconds = timeoutValue.GetInt32();
            }
            if (config.Parameters.TryGetValue("retry_interval_ms", out var retryValue))
            {
                retryIntervalMs = retryValue.GetInt32();
            }
            if (config.Parameters.TryGetValue("test_host", out var hostValue))
            {
                testHost = hostValue.GetString() ?? "8.8.8.8";
            }
        }

        return new InternetConnectionValidator(timeoutSeconds, retryIntervalMs, testHost);
    }
}
