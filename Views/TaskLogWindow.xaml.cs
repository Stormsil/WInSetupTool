using System.Windows;
using WInSetupTool.Models;

namespace WInSetupTool.Views;

public partial class TaskLogWindow : Window
{
    private readonly TaskProgressItem _task;

    public TaskLogWindow(TaskProgressItem task)
    {
        InitializeComponent();

        _task = task;
        TaskNameText.Text = task.TaskName;
        GroupNameText.Text = task.GroupName;
        LogItems.ItemsSource = task.Logs;
    }

    private void CopyLogs_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var logsText = string.Join(Environment.NewLine, _task.Logs);
            Clipboard.SetText(logsText);

            // Visual feedback
            var button = sender as System.Windows.Controls.Button;
            if (button != null)
            {
                var originalContent = button.Content;
                button.Content = "✓ Copied!";
                Task.Delay(1500).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() => button.Content = originalContent);
                });
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to copy logs: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
