using System.Windows;
using WInSetupTool.ViewModels;

namespace WInSetupTool.Views;

public partial class TaskSelectionWindow : Window
{
    private readonly TaskSelectionViewModel _viewModel;

    public bool StartSetup { get; private set; } = false;

    public TaskSelectionWindow(TaskSelectionViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.SelectAll();
    }

    private void DeselectAll_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.DeselectAll();
    }

    private void StartSetup_Click(object sender, RoutedEventArgs e)
    {
        var enabledCount = _viewModel.GetEnabledTasksCount();

        if (enabledCount == 0)
        {
            MessageBox.Show("Please select at least one task to execute.", "No Tasks Selected",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var result = MessageBox.Show($"Start setup with {enabledCount} selected tasks?", "Confirm",
            MessageBoxButton.YesNo, MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            StartSetup = true;
            Close();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        StartSetup = false;
        Close();
    }
}
