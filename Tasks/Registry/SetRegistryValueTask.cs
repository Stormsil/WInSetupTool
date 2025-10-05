using Microsoft.Win32;
using WInSetupTool.Core.Interfaces;
using TaskStatus = WInSetupTool.Core.Interfaces.TaskStatus;

namespace WInSetupTool.Tasks.Registry;

public class SetRegistryValueTask : BaseTask
{
    private readonly string _keyPath;
    private readonly string _valueName;
    private readonly object _value;
    private readonly string _valueKind;
    private object? _originalValue;

    public override string Id => $"registry_set_{_keyPath}_{_valueName}".Replace("\\", "_").Replace(" ", "_");
    public override string Name => $"Set Registry: {_valueName}";
    public override string Description => $"Set {_keyPath}\\{_valueName} = {_value}";
    public override string Category => "Registry";

    public SetRegistryValueTask(string keyPath, string valueName, object value, string valueKind = "String")
    {
        _keyPath = keyPath;
        _valueName = valueName;
        _value = value;
        _valueKind = valueKind;
    }

    protected override async Task<TaskResult> ExecuteInternalAsync(IProgress<TaskProgress>? progress, CancellationToken cancellationToken)
    {
        var result = new TaskResult();

        await Task.Run(() =>
        {
            try
            {
                ReportProgress(progress, TaskStatus.Running, 30, "Reading current value...");
                _originalValue = Registry.GetValue(_keyPath, _valueName);

                ReportProgress(progress, TaskStatus.Running, 60, "Setting new value...");
                var kind = Registry.ParseValueKind(_valueKind);
                var success = Registry.SetValue(_keyPath, _valueName, _value, kind);

                if (success)
                {
                    result.Success = true;
                    result.Message = $"Registry value set successfully";
                    result.Metadata["original_value"] = _originalValue?.ToString() ?? "null";
                    result.Metadata["new_value"] = _value.ToString() ?? "null";
                }
                else
                {
                    result.Success = false;
                    result.Error = "Failed to set registry value";
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }
        }, cancellationToken);

        return result;
    }

    public override async Task<bool> RollbackAsync()
    {
        if (_originalValue != null)
        {
            var kind = Registry.ParseValueKind(_valueKind);
            return await Task.Run(() => Registry.SetValue(_keyPath, _valueName, _originalValue, kind));
        }
        else
        {
            return await Task.Run(() => Registry.DeleteValue(_keyPath, _valueName));
        }
    }
}
