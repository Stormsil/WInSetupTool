using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using WInSetupTool.Actions;

namespace WInSetupTool.ViewModels;

public class TaskSelectionViewModel : INotifyPropertyChanged
{
    public ObservableCollection<ActionGroup> ActionGroups { get; } = new();

    public TaskSelectionViewModel(List<ActionGroup> actionGroups)
    {
        foreach (var group in actionGroups)
        {
            ActionGroups.Add(group);
        }
    }

    public void SelectAll()
    {
        foreach (var group in ActionGroups)
        {
            group.IsEnabled = true;
            foreach (var task in group.Tasks)
            {
                task.IsEnabled = true;
            }
        }
        OnPropertyChanged(nameof(ActionGroups));
    }

    public void DeselectAll()
    {
        foreach (var group in ActionGroups)
        {
            group.IsEnabled = false;
            foreach (var task in group.Tasks)
            {
                task.IsEnabled = false;
            }
        }
        OnPropertyChanged(nameof(ActionGroups));
    }

    public int GetEnabledTasksCount()
    {
        return ActionGroups
            .Where(g => g.IsEnabled)
            .SelectMany(g => g.Tasks)
            .Count(t => t.IsEnabled);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
