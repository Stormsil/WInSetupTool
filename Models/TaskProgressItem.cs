using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace WInSetupTool.Models;

public class TaskProgressItem : INotifyPropertyChanged
{
    private string _taskId = string.Empty;
    private string _taskName = string.Empty;
    private string _groupName = string.Empty;
    private TaskExecutionStatus _status = TaskExecutionStatus.Pending;
    private string _statusText = "В очереди";
    private double _progress = 0;
    private string _error = string.Empty;

    public string TaskId
    {
        get => _taskId;
        set { _taskId = value; OnPropertyChanged(); }
    }

    public string TaskName
    {
        get => _taskName;
        set { _taskName = value; OnPropertyChanged(); }
    }

    public string GroupName
    {
        get => _groupName;
        set { _groupName = value; OnPropertyChanged(); }
    }

    public TaskExecutionStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged();
            UpdateStatusText();
        }
    }

    public string StatusText
    {
        get => _statusText;
        private set { _statusText = value; OnPropertyChanged(); }
    }

    public double Progress
    {
        get => _progress;
        set { _progress = value; OnPropertyChanged(); }
    }

    public string Error
    {
        get => _error;
        set { _error = value; OnPropertyChanged(); }
    }

    public ObservableCollection<string> Logs { get; } = new();

    private void UpdateStatusText()
    {
        StatusText = _status switch
        {
            TaskExecutionStatus.Pending => "В очереди",
            TaskExecutionStatus.Running => "Выполняется...",
            TaskExecutionStatus.Completed => "Выполнено",
            TaskExecutionStatus.Failed => "Ошибка",
            TaskExecutionStatus.Skipped => "Пропущено",
            TaskExecutionStatus.Excluded => "Исключено",
            _ => "Неизвестно"
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public enum TaskExecutionStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Skipped,
    Excluded
}
