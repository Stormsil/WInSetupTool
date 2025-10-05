using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using WInSetupTool.Models;

namespace WInSetupTool.Views;

public partial class TaskProgressView : UserControl
{
    public ObservableCollection<TaskProgressItem> Tasks { get; } = new();

    public event EventHandler<TaskProgressItem>? TaskClicked;

    public TaskProgressView()
    {
        InitializeComponent();
        // ItemsSource is set in XAML to use GroupedTasks CollectionViewSource
    }

    private void TaskItem_Click(object sender, MouseButtonEventArgs e)
    {
        if (sender is Border border && border.DataContext is TaskProgressItem task)
        {
            TaskClicked?.Invoke(this, task);
        }
    }
}
