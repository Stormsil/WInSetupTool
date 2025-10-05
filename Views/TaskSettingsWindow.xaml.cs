using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using WInSetupTool.Actions;
using WInSetupTool.ViewModels;

namespace WInSetupTool.Views;

public partial class TaskSettingsWindow : Window
{
    private readonly List<ActionGroup> _actionGroups;
    private readonly string _configPath;
    private bool _changesSaved = false;
    private readonly Action? _resetProgressCallback;
    private readonly MainViewModel? _viewModel;

    public TaskSettingsWindow(List<ActionGroup> actionGroups, string configPath, Action? resetProgressCallback = null, MainViewModel? viewModel = null)
    {
        InitializeComponent();

        _actionGroups = actionGroups;
        _configPath = configPath;
        _resetProgressCallback = resetProgressCallback;
        _viewModel = viewModel;

        TaskGroupsControl.ItemsSource = _actionGroups;
        ConfigNameText.Text = $"Configuration: {Path.GetFileNameWithoutExtension(configPath)}";
    }

    public bool ChangesSaved => _changesSaved;

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var group in _actionGroups)
        {
            group.IsEnabled = true;
            foreach (var task in group.Tasks)
            {
                task.IsEnabled = true;
            }
        }

        // Refresh UI
        TaskGroupsControl.ItemsSource = null;
        TaskGroupsControl.ItemsSource = _actionGroups;
    }

    private void DeselectAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var group in _actionGroups)
        {
            group.IsEnabled = false;
            foreach (var task in group.Tasks)
            {
                task.IsEnabled = false;
            }
        }

        // Refresh UI
        TaskGroupsControl.ItemsSource = null;
        TaskGroupsControl.ItemsSource = _actionGroups;
    }

    private void GroupCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox checkBox && checkBox.DataContext is ActionGroup group)
        {
            // Update all tasks in group to match group's IsEnabled state
            foreach (var task in group.Tasks)
            {
                task.IsEnabled = group.IsEnabled;
            }

            // Refresh UI
            TaskGroupsControl.ItemsSource = null;
            TaskGroupsControl.ItemsSource = _actionGroups;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _viewModel?.AddLog("INFO", $"[SAVE] Config path: {_configPath}");
            _viewModel?.AddLog("INFO", $"[SAVE] File exists: {File.Exists(_configPath)}");

            // Read existing JSON
            var jsonText = await File.ReadAllTextAsync(_configPath);
            using var doc = JsonDocument.Parse(jsonText);
            var root = doc.RootElement;

            // Build new JSON with updated IsEnabled states
            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
            {
                writer.WriteStartObject();

                // Copy all root properties
                foreach (var prop in root.EnumerateObject())
                {
                    if (prop.Name == "action_groups")
                    {
                        writer.WritePropertyName("action_groups");
                        writer.WriteStartArray();

                        var groupIndex = 0;
                        foreach (var group in prop.Value.EnumerateArray())
                        {
                            writer.WriteStartObject();

                            foreach (var groupProp in group.EnumerateObject())
                            {
                                if (groupProp.Name == "enabled" && groupIndex < _actionGroups.Count)
                                {
                                    writer.WriteBoolean("enabled", _actionGroups[groupIndex].IsEnabled);
                                }
                                else if (groupProp.Name == "tasks")
                                {
                                    writer.WritePropertyName("tasks");
                                    writer.WriteStartArray();

                                    var taskIndex = 0;
                                    foreach (var task in groupProp.Value.EnumerateArray())
                                    {
                                        writer.WriteStartObject();

                                        foreach (var taskProp in task.EnumerateObject())
                                        {
                                            if (taskProp.Name == "enabled" && groupIndex < _actionGroups.Count &&
                                                taskIndex < _actionGroups[groupIndex].Tasks.Count)
                                            {
                                                writer.WriteBoolean("enabled", _actionGroups[groupIndex].Tasks[taskIndex].IsEnabled);
                                            }
                                            else
                                            {
                                                writer.WritePropertyName(taskProp.Name);
                                                taskProp.Value.WriteTo(writer);
                                            }
                                        }

                                        writer.WriteEndObject();
                                        taskIndex++;
                                    }

                                    writer.WriteEndArray();
                                }
                                else
                                {
                                    writer.WritePropertyName(groupProp.Name);
                                    groupProp.Value.WriteTo(writer);
                                }
                            }

                            writer.WriteEndObject();
                            groupIndex++;
                        }

                        writer.WriteEndArray();
                    }
                    else
                    {
                        writer.WritePropertyName(prop.Name);
                        prop.Value.WriteTo(writer);
                    }
                }

                writer.WriteEndObject();
            }

            // Write to file
            var updatedJson = System.Text.Encoding.UTF8.GetString(stream.ToArray());

            _viewModel?.AddLog("INFO", $"[SAVE] Writing to: {_configPath}");
            _viewModel?.AddLog("INFO", $"[SAVE] Updated groups count: {_actionGroups.Count}");
            foreach (var group in _actionGroups.Take(2))
            {
                _viewModel?.AddLog("INFO", $"[SAVE] Group '{group.Name}' IsEnabled={group.IsEnabled}");
                foreach (var task in group.Tasks.Take(2))
                {
                    _viewModel?.AddLog("INFO", $"[SAVE]   Task '{task.Name}' IsEnabled={task.IsEnabled}");
                }
            }

            await File.WriteAllTextAsync(_configPath, updatedJson);

            // Verify write
            var verifyText = await File.ReadAllTextAsync(_configPath);
            _viewModel?.AddLog("SUCCESS", $"[SAVE] Configuration saved successfully");

            _changesSaved = true;
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error saving configuration: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void ResetProgress_Click(object sender, RoutedEventArgs e)
    {
        var result = MessageBox.Show(
            "This will reset all completed tasks. They will run again on next execution. Continue?",
            "Reset Progress",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _resetProgressCallback?.Invoke();
        }
    }
}
