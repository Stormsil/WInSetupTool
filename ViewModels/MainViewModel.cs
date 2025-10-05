using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Core.Utilities;
using WInSetupTool.Models;
using WInSetupTool.Pipeline;

namespace WInSetupTool.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private readonly ConfigurationLoader _configLoader;
    private SetupPipeline? _pipeline;
    private SetupConfiguration? _configuration;
    private ProgressTracker? _progressTracker;
    private string _currentConfigName = "default";

    private string _statusText = "Ready";
    private double _overallProgress = 0;
    private string _currentTask = "Waiting to start...";
    private string _logOutput = "";
    private bool _isRunning = false;
    private string _statsText = "0 / 0 tasks completed";

    public string StatusText
    {
        get => _statusText;
        set { _statusText = value; OnPropertyChanged(); }
    }

    public double OverallProgress
    {
        get => _overallProgress;
        set { _overallProgress = value; OnPropertyChanged(); }
    }

    public string CurrentTask
    {
        get => _currentTask;
        set { _currentTask = value; OnPropertyChanged(); }
    }

    public string LogOutput
    {
        get => _logOutput;
        set { _logOutput = value; OnPropertyChanged(); }
    }

    public bool IsRunning
    {
        get => _isRunning;
        set { _isRunning = value; OnPropertyChanged(); OnPropertyChanged(nameof(CanStart)); }
    }

    public string StatsText
    {
        get => _statsText;
        set { _statsText = value; OnPropertyChanged(); }
    }

    public bool CanStart => !IsRunning;

    public ObservableCollection<LogEntry> Logs { get; } = new();
    public ObservableCollection<LogEntry> FilteredLogs { get; } = new();
    public ObservableCollection<TaskProgressItem> TaskProgressItems { get; } = new();

    private string _logFilter = "Info";
    public string LogFilter
    {
        get => _logFilter;
        set
        {
            _logFilter = value;
            OnPropertyChanged();
            ApplyLogFilter();
        }
    }

    public MainViewModel()
    {
        _configLoader = new ConfigurationLoader();
        Logs.CollectionChanged += (s, e) => ApplyLogFilter();
    }

    private void ApplyLogFilter()
    {
        FilteredLogs.Clear();

        foreach (var log in Logs)
        {
            bool shouldShow = _logFilter switch
            {
                "Info" => log.Level != "DEBUG", // Show all except DEBUG
                "Debug" => true, // Show everything including DEBUG
                _ => log.Level != "DEBUG" // Default to Info
            };

            if (shouldShow)
            {
                FilteredLogs.Add(log);
            }
        }
    }

    public string GetAllLogsAsText()
    {
        return string.Join(Environment.NewLine, Logs.Select(log => $"[{log.Timestamp}] [{log.Level}] {log.Message}"));
    }

    public void ResetProgress()
    {
        if (_progressTracker != null)
        {
            _progressTracker.ClearProgress();
            AddLog("INFO", "Progress has been reset");

            // Update TaskProgressItems
            foreach (var item in TaskProgressItems)
            {
                if (item.Status == TaskExecutionStatus.Completed)
                {
                    item.Status = TaskExecutionStatus.Pending;
                }
            }

            // Update stats
            StatsText = $"0 / {TaskProgressItems.Count} tasks completed";
        }
    }

    public async Task LoadConfigurationAsync(string configPath)
    {
        try
        {
            _currentConfigName = Path.GetFileNameWithoutExtension(configPath);
            _progressTracker = new ProgressTracker(_currentConfigName);

            AddLog("DEBUG", $"[LoadConfig] Starting configuration load from: {configPath}");
            AddLog("DEBUG", $"[LoadConfig] File exists: {System.IO.File.Exists(configPath)}");
            AddLog("INFO", $"Loading configuration from: {configPath}");

            _configuration = await _configLoader.LoadConfigurationAsync(configPath);

            if (_configuration == null)
            {
                AddLog("ERROR", "Failed to load configuration file");
                AddLog("DEBUG", "[LoadConfig] Configuration object is null after loading");
                return;
            }

            AddLog("DEBUG", $"[LoadConfig] Configuration parsed: Name='{_configuration.Name}', Description='{_configuration.Description}'");
            AddLog("DEBUG", $"[LoadConfig] Total groups: {_configuration.ActionGroups?.Count ?? 0}");

            _pipeline = _configLoader.BuildPipeline(_configuration);

            var actionGroups = _pipeline.GetActionGroups();
            var totalTasks = actionGroups.Sum(g => g.Tasks.Count);
            var completedTasks = _progressTracker.GetCompletedCount();

            AddLog("DEBUG", $"[LoadConfig] Pipeline built: {actionGroups.Count} groups, {totalTasks} total tasks");
            AddLog("DEBUG", $"[LoadConfig] Progress: {completedTasks} tasks already completed");

            AddLog("SUCCESS", $"Configuration loaded: {_configuration.Name}");
            StatusText = $"{_configuration.Name} - {totalTasks} tasks in {actionGroups.Count} groups";
            StatsText = $"{completedTasks} / {totalTasks} tasks completed";

            // Populate TaskProgressItems
            TaskProgressItems.Clear();
            foreach (var group in actionGroups)
            {
                AddLog("DEBUG", $"[LoadConfig] Group '{group.Name}' IsEnabled={group.IsEnabled}, Tasks={group.Tasks.Count}");
                foreach (var task in group.Tasks)
                {
                    AddLog("DEBUG", $"[LoadConfig]   Task '{task.Name}' IsEnabled={task.IsEnabled}");
                    var progressItem = new TaskProgressItem
                    {
                        TaskId = task.Id,
                        TaskName = task.Name,
                        GroupName = group.Name,
                        Status = !task.IsEnabled
                            ? TaskExecutionStatus.Excluded
                            : _progressTracker.IsTaskCompleted(task.Id)
                                ? TaskExecutionStatus.Completed
                                : TaskExecutionStatus.Pending
                    };
                    TaskProgressItems.Add(progressItem);
                }
            }
        }
        catch (Exception ex)
        {
            AddLog("ERROR", $"Error loading configuration: {ex.Message}");
            AddLog("DEBUG", $"[LoadConfig] Exception stack trace: {ex.StackTrace}");
        }
    }

    public SetupPipeline? GetPipeline() => _pipeline;

    public async Task StartSetupAsync()
    {
        if (_pipeline == null)
        {
            AddLog("ERROR", "Pipeline is null, cannot start setup");
            return;
        }

        AddLog("DEBUG", "[StartSetup] Initializing setup execution");
        IsRunning = true;
        OverallProgress = 0;
        StatusText = "Running setup...";

        var actionGroups = _pipeline.GetActionGroups();
        var totalTasks = actionGroups.Sum(g => g.Tasks.Count(t => t.IsEnabled));
        AddLog("DEBUG", $"[StartSetup] Enabled tasks: {totalTasks} of {actionGroups.Sum(g => g.Tasks.Count)}");

        AddLog("INFO", "═══════════════════════════════════════════════");
        AddLog("INFO", "Starting Windows Setup Tool");
        AddLog("INFO", "═══════════════════════════════════════════════");

        var progress = new Progress<PipelineProgress>(p =>
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                OverallProgress = p.OverallPercent;
                CurrentTask = p.Message;
                StatusText = $"[{p.CompletedGroups + 1}/{p.TotalGroups}] {p.CurrentGroup}";

                var logLevel = p.Status switch
                {
                    Core.Interfaces.TaskStatus.Completed => "SUCCESS",
                    Core.Interfaces.TaskStatus.Failed => "ERROR",
                    Core.Interfaces.TaskStatus.Skipped => "WARN",
                    _ => "INFO"
                };

                AddLog(logLevel, p.Message);

                // Update TaskProgressItem status
                if (!string.IsNullOrEmpty(p.TaskId))
                {
                    var taskItem = TaskProgressItems.FirstOrDefault(t => t.TaskId == p.TaskId);
                    if (taskItem != null)
                    {
                        taskItem.Status = p.Status switch
                        {
                            Core.Interfaces.TaskStatus.Running => TaskExecutionStatus.Running,
                            Core.Interfaces.TaskStatus.Completed => TaskExecutionStatus.Completed,
                            Core.Interfaces.TaskStatus.Failed => TaskExecutionStatus.Failed,
                            Core.Interfaces.TaskStatus.Skipped => TaskExecutionStatus.Skipped,
                            _ => TaskExecutionStatus.Pending
                        };

                        // Add log message to individual task
                        taskItem.Logs.Add($"[{DateTime.Now:HH:mm:ss}] {p.Message}");

                        // Mark completed in progress tracker
                        if (p.Status == Core.Interfaces.TaskStatus.Completed && _progressTracker != null)
                        {
                            _progressTracker.MarkTaskCompleted(p.TaskId);
                        }
                    }
                }
            });
        });

        try
        {
            var result = await _pipeline.ExecuteAsync(progress, _progressTracker);

            // Calculate actual progress based on completed tasks vs enabled tasks
            var enabledTasksCount = TaskProgressItems.Count(t => t.Status != TaskExecutionStatus.Excluded);
            var completedCount = TaskProgressItems.Count(t => t.Status == TaskExecutionStatus.Completed);

            OverallProgress = enabledTasksCount > 0
                ? (completedCount * 100.0 / enabledTasksCount)
                : 0;
            StatsText = $"{completedCount} / {enabledTasksCount} tasks completed";

            AddLog("INFO", "═══════════════════════════════════════════════");
            if (result.Success)
            {
                AddLog("SUCCESS", $"Setup completed successfully in {result.Duration.TotalMinutes:F2} minutes");
                AddLog("SUCCESS", $"Groups: {result.CompletedGroups}/{result.TotalGroups} | Tasks: {result.CompletedTasks}/{result.TotalTasks}");
                StatusText = "Setup completed successfully";
            }
            else
            {
                AddLog("ERROR", $"Setup stopped due to error after {result.Duration.TotalMinutes:F2} minutes");
                AddLog("ERROR", $"Completed: {result.CompletedTasks} | Failed: {result.FailedTasks}");
                foreach (var error in result.Errors.Take(5))
                {
                    AddLog("ERROR", $"  - {error}");
                }
                StatusText = "Setup stopped on error";
            }
            AddLog("INFO", "═══════════════════════════════════════════════");
        }
        catch (Exception ex)
        {
            AddLog("ERROR", $"Fatal error: {ex.Message}");
            StatusText = "Setup failed";
        }
        finally
        {
            IsRunning = false;
        }
    }

    public void AddLog(string level, string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss");
        var logEntry = new LogEntry
        {
            Timestamp = timestamp,
            Level = level,
            Message = message
        };

        Application.Current?.Dispatcher.Invoke(() =>
        {
            Logs.Add(logEntry);
            LogOutput += $"[{timestamp}] [{level}] {message}\n";
        });
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class LogEntry
{
    public string Timestamp { get; set; } = string.Empty;
    public string Level { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
