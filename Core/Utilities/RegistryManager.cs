using Microsoft.Win32;

namespace WInSetupTool.Core.Utilities;

public class RegistryManager
{
    public bool SetValue(string keyPath, string valueName, object value, RegistryValueKind valueKind = RegistryValueKind.String)
    {
        try
        {
            var (hive, subKeyPath) = ParseKeyPath(keyPath);
            using var key = hive?.CreateSubKey(subKeyPath);

            if (key == null)
                return false;

            key.SetValue(valueName, value, valueKind);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public object? GetValue(string keyPath, string valueName)
    {
        try
        {
            var (hive, subKeyPath) = ParseKeyPath(keyPath);
            using var key = hive?.OpenSubKey(subKeyPath);
            return key?.GetValue(valueName);
        }
        catch
        {
            return null;
        }
    }

    public bool DeleteValue(string keyPath, string valueName)
    {
        try
        {
            var (hive, subKeyPath) = ParseKeyPath(keyPath);
            using var key = hive?.OpenSubKey(subKeyPath, true);
            key?.DeleteValue(valueName);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool KeyExists(string keyPath)
    {
        try
        {
            var (hive, subKeyPath) = ParseKeyPath(keyPath);
            using var key = hive?.OpenSubKey(subKeyPath);
            return key != null;
        }
        catch
        {
            return false;
        }
    }

    private (RegistryKey? hive, string subKeyPath) ParseKeyPath(string keyPath)
    {
        var parts = keyPath.Split('\\', 2);
        if (parts.Length < 2)
            return (null, string.Empty);

        var hive = parts[0].ToUpper() switch
        {
            "HKEY_LOCAL_MACHINE" or "HKLM" => Registry.LocalMachine,
            "HKEY_CURRENT_USER" or "HKCU" => Registry.CurrentUser,
            "HKEY_CLASSES_ROOT" or "HKCR" => Registry.ClassesRoot,
            "HKEY_USERS" or "HKU" => Registry.Users,
            "HKEY_CURRENT_CONFIG" or "HKCC" => Registry.CurrentConfig,
            _ => null
        };

        return (hive, parts[1]);
    }

    public RegistryValueKind ParseValueKind(string kind)
    {
        return kind.ToLower() switch
        {
            "string" => RegistryValueKind.String,
            "dword" => RegistryValueKind.DWord,
            "qword" => RegistryValueKind.QWord,
            "binary" => RegistryValueKind.Binary,
            "multistring" => RegistryValueKind.MultiString,
            "expandstring" => RegistryValueKind.ExpandString,
            _ => RegistryValueKind.String
        };
    }
}
