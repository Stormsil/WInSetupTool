using Microsoft.Win32;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

public class RegistryValueValidator : ITaskValidator
{
    private readonly ValidationConfig _config;

    public RegistryValueValidator(ValidationConfig config)
    {
        _config = config;
    }

    public async Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        if (string.IsNullOrEmpty(_config.Target))
            return ValidationResult.Failure("Registry key path not specified");

        var parts = _config.Target.Split('\\', 2);
        if (parts.Length < 2)
            return ValidationResult.Failure("Invalid registry path format");

        var hive = GetRegistryHive(parts[0]);
        if (hive == null)
            return ValidationResult.Failure($"Unknown registry hive: {parts[0]}");

        var keyPath = parts[1];
        var lastBackslash = keyPath.LastIndexOf('\\');
        var subKeyPath = lastBackslash > 0 ? keyPath.Substring(0, lastBackslash) : keyPath;
        var valueName = lastBackslash > 0 ? keyPath.Substring(lastBackslash + 1) : string.Empty;

        for (int i = 0; i <= _config.RetryCount; i++)
        {
            using var key = hive.OpenSubKey(subKeyPath);
            if (key != null)
            {
                var value = key.GetValue(valueName);
                if (value != null)
                {
                    if (string.IsNullOrEmpty(_config.ExpectedValue) || value.ToString() == _config.ExpectedValue)
                        return ValidationResult.Success($"Registry value found: {value}");
                }
            }

            if (i < _config.RetryCount)
                await Task.Delay(_config.RetryDelay);
        }

        return ValidationResult.Failure($"Registry value not found or does not match: {_config.Target}");
    }

    private RegistryKey? GetRegistryHive(string hive)
    {
        return hive.ToUpper() switch
        {
            "HKLM" or "HKEY_LOCAL_MACHINE" => Registry.LocalMachine,
            "HKCU" or "HKEY_CURRENT_USER" => Registry.CurrentUser,
            "HKCR" or "HKEY_CLASSES_ROOT" => Registry.ClassesRoot,
            "HKU" or "HKEY_USERS" => Registry.Users,
            "HKCC" or "HKEY_CURRENT_CONFIG" => Registry.CurrentConfig,
            _ => null
        };
    }
}
