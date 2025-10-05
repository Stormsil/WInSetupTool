using Microsoft.Win32;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

/// <summary>
/// Проверяет что программа установлена через реестр Windows
/// </summary>
public class ProgramInstalledValidator : ITaskValidator
{
    private readonly ValidationConfig _config;

    public ProgramInstalledValidator(ValidationConfig config)
    {
        _config = config;
    }

    public async Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        if (string.IsNullOrEmpty(_config.Target))
            return ValidationResult.Failure("Program name not specified");

        var programName = _config.Target;

        for (int i = 0; i <= _config.RetryCount; i++)
        {
            // Check both 64-bit and 32-bit registry paths
            var paths = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (var path in paths)
            {
                using var key = Registry.LocalMachine.OpenSubKey(path);
                if (key == null) continue;

                foreach (var subKeyName in key.GetSubKeyNames())
                {
                    using var subKey = key.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    var displayName = subKey.GetValue("DisplayName") as string;
                    if (displayName != null &&
                        (displayName.Equals(programName, StringComparison.OrdinalIgnoreCase) ||
                         displayName.Contains(programName, StringComparison.OrdinalIgnoreCase)))
                    {
                        var version = subKey.GetValue("DisplayVersion") as string ?? "Unknown";
                        return ValidationResult.Success($"Program installed: {displayName} (v{version})");
                    }
                }
            }

            // Also check HKCU for per-user installations
            using var userKey = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall");
            if (userKey != null)
            {
                foreach (var subKeyName in userKey.GetSubKeyNames())
                {
                    using var subKey = userKey.OpenSubKey(subKeyName);
                    if (subKey == null) continue;

                    var displayName = subKey.GetValue("DisplayName") as string;
                    if (displayName != null &&
                        (displayName.Equals(programName, StringComparison.OrdinalIgnoreCase) ||
                         displayName.Contains(programName, StringComparison.OrdinalIgnoreCase)))
                    {
                        var version = subKey.GetValue("DisplayVersion") as string ?? "Unknown";
                        return ValidationResult.Success($"Program installed (user): {displayName} (v{version})");
                    }
                }
            }

            if (i < _config.RetryCount)
                await Task.Delay(_config.RetryDelay);
        }

        return ValidationResult.Failure($"Program not found in registry: {programName}");
    }
}
