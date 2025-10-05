using System.IO;
using System.Windows;
using System.Collections.Specialized;
using System.Windows.Input;
using System.Windows.Media.Animation;
using WInSetupTool.ViewModels;
using WInSetupTool.Models;
using WInSetupTool.Views;

namespace WInSetupTool;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly TrayIconManager _trayIcon;
    private const string ConfigsFolder = "Configs";
    private static readonly string UserConfigsFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "WInSetupTool",
        "Configs");
    private bool _isCompactMode = false;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel();
        DataContext = _viewModel;

        // Setup system tray
        _trayIcon = new TrayIconManager(this);

        // Bind TaskProgressView to ViewModel's TaskProgressItems
        TaskProgressView.Tasks.Clear();
        foreach (var item in _viewModel.TaskProgressItems)
        {
            TaskProgressView.Tasks.Add(item);
        }
        _viewModel.TaskProgressItems.CollectionChanged += (s, e) =>
        {
            if (e.NewItems != null)
            {
                foreach (TaskProgressItem item in e.NewItems)
                {
                    TaskProgressView.Tasks.Add(item);
                }
            }
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
            {
                TaskProgressView.Tasks.Clear();
            }
        };

        // Sync compact view with ViewModel
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        InitializeUserConfigs();
        LoadAvailableConfigs();

        if (ConfigSelector.Items.Count > 0)
        {
            ConfigSelector.SelectedIndex = 0;
        }
    }

    private void InitializeUserConfigs()
    {
        // Create user config folder if it doesn't exist
        if (!Directory.Exists(UserConfigsFolder))
        {
            Directory.CreateDirectory(UserConfigsFolder);
        }

        // Copy default configs from application folder to user folder if they don't exist
        var appConfigsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConfigsFolder);
        if (Directory.Exists(appConfigsPath))
        {
            var appConfigFiles = Directory.GetFiles(appConfigsPath, "*.json");
            foreach (var appConfigFile in appConfigFiles)
            {
                var fileName = Path.GetFileName(appConfigFile);
                var userConfigFile = Path.Combine(UserConfigsFolder, fileName);

                // Only copy if user config doesn't exist (preserve user edits)
                if (!File.Exists(userConfigFile))
                {
                    File.Copy(appConfigFile, userConfigFile);
                    System.Diagnostics.Debug.WriteLine($"[INIT] Copied {fileName} to user configs");
                }
            }
        }
    }

    private void LoadAvailableConfigs()
    {
        // Load configs from user folder (not application folder)
        if (!Directory.Exists(UserConfigsFolder))
        {
            Directory.CreateDirectory(UserConfigsFolder);
        }

        var configFiles = Directory.GetFiles(UserConfigsFolder, "*.json");

        ConfigSelector.Items.Clear();

        foreach (var file in configFiles)
        {
            var fileName = Path.GetFileNameWithoutExtension(file);
            ConfigSelector.Items.Add(fileName);
        }

        if (configFiles.Length == 0)
        {
            MessageBox.Show($"No configuration files found in: {UserConfigsFolder}\n\nPlease add .json configuration files to Configs folder.",
                "No Configs Found", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void ConfigSelector_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ConfigSelector.SelectedItem == null) return;

        var configName = ConfigSelector.SelectedItem.ToString();
        var configPath = Path.Combine(UserConfigsFolder, $"{configName}.json");

        await _viewModel.LoadConfigurationAsync(configPath);
    }
    private async void StartButton_Click(object sender, RoutedEventArgs e)
    {
        var pipeline = _viewModel.GetPipeline();
        if (pipeline == null) return;

        await _viewModel.StartSetupAsync();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.IsRunning)
        {
            var result = MessageBox.Show("Setup is currently running. Are you sure you want to exit?",
                "Confirm Exit", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;
        }

        Application.Current.Shutdown();
    }


    private void LogLevelFilter_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_viewModel == null || LogLevelFilter?.SelectedItem == null) return;

        if (LogLevelFilter.SelectedItem is System.Windows.Controls.ComboBoxItem selected)
        {
            var filterText = selected.Content.ToString();
            _viewModel.LogFilter = filterText ?? "Info";
        }
    }

    private void CopyLogsButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var logsText = _viewModel.GetAllLogsAsText();
            System.Windows.Clipboard.SetText(logsText);

            // Simple visual feedback
            var button = sender as System.Windows.Controls.Button;
            if (button != null)
            {
                var originalContent = button.Content;
                button.Content = "✓";
                Task.Delay(1000).ContinueWith(_ =>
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

    private async void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var pipeline = _viewModel.GetPipeline();
        if (pipeline == null)
        {
            MessageBox.Show("No configuration loaded", "Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var actionGroups = pipeline.GetActionGroups();
        var currentConfigPath = Path.Combine(UserConfigsFolder,
            ConfigSelector.SelectedItem?.ToString() + ".json");

        var settingsWindow = new TaskSettingsWindow(actionGroups, currentConfigPath, () => _viewModel.ResetProgress(), _viewModel)
        {
            Owner = this
        };

        if (settingsWindow.ShowDialog() == true && settingsWindow.ChangesSaved)
        {
            // Reload configuration
            var selectedConfig = ConfigSelector.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(selectedConfig))
            {
                var configPath = Path.Combine(UserConfigsFolder, $"{selectedConfig}.json");
                System.Diagnostics.Debug.WriteLine($"[RELOAD] Reloading config from: {configPath}");
                await _viewModel.LoadConfigurationAsync(configPath);
            }
        }
    }

    // ========== OVERLAY FUNCTIONALITY ==========

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.E && Keyboard.Modifiers == ModifierKeys.Control)
        {
            ToggleMode();
            e.Handled = true;
        }
        else if (e.Key == Key.H && Keyboard.Modifiers == ModifierKeys.Control)
        {
            this.Hide();
            _trayIcon.ShowTrayIcon();
            e.Handled = true;
        }
    }

    private void Border_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMode();
        }
        else if (e.LeftButton == MouseButtonState.Pressed)
        {
            this.DragMove();
        }
    }

    private void CompactButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchToCompactMode();
    }

    private void ExpandButton_Click(object sender, RoutedEventArgs e)
    {
        SwitchToFullMode();
    }

    private void HideButton_Click(object sender, RoutedEventArgs e)
    {
        this.Hide();
        _trayIcon.ShowTrayIcon();
    }

    protected override void OnClosed(EventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnClosed(e);
    }

    private void ToggleMode()
    {
        if (_isCompactMode)
            SwitchToFullMode();
        else
            SwitchToCompactMode();
    }

    private void SwitchToCompactMode()
    {
        if (_isCompactMode) return;

        _isCompactMode = true;

        // First hide FullView and show CompactView
        FullView.Visibility = Visibility.Collapsed;
        CompactView.Visibility = Visibility.Visible;
        UpdateCompactView();

        var widthAnimation = new DoubleAnimation
        {
            From = this.Width,
            To = 350,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
        };

        var heightAnimation = new DoubleAnimation
        {
            From = this.Height,
            To = 120,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
        };

        widthAnimation.Completed += (s, e) => { this.Width = 350; };
        heightAnimation.Completed += (s, e) => { this.Height = 120; };

        this.BeginAnimation(Window.WidthProperty, widthAnimation);
        this.BeginAnimation(Window.HeightProperty, heightAnimation);
    }

    private void SwitchToFullMode()
    {
        if (!_isCompactMode) return;

        _isCompactMode = false;

        // First hide CompactView and show FullView
        CompactView.Visibility = Visibility.Collapsed;
        FullView.Visibility = Visibility.Visible;

        var widthAnimation = new DoubleAnimation
        {
            From = this.Width,
            To = 950,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
        };

        var heightAnimation = new DoubleAnimation
        {
            From = this.Height,
            To = 600,
            Duration = TimeSpan.FromMilliseconds(200),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
        };

        widthAnimation.Completed += (s, e) => { this.Width = 950; };
        heightAnimation.Completed += (s, e) => { this.Height = 600; };

        this.BeginAnimation(Window.WidthProperty, widthAnimation);
        this.BeginAnimation(Window.HeightProperty, heightAnimation);
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (_isCompactMode && (e.PropertyName == nameof(_viewModel.StatusText) ||
                               e.PropertyName == nameof(_viewModel.OverallProgress) ||
                               e.PropertyName == nameof(_viewModel.StatsText)))
        {
            UpdateCompactView();
        }
    }

    private void UpdateCompactView()
    {
        if (!_isCompactMode) return;

        Dispatcher.Invoke(() =>
        {
            CompactStatus.Text = _viewModel.StatusText;
            CompactTaskText.Text = _viewModel.StatsText;
            CompactProgressPercent.Text = $"{_viewModel.OverallProgress:F0}%";
        });
    }

    private void TaskProgressView_TaskClicked(object? sender, TaskProgressItem task)
    {
        var logWindow = new TaskLogWindow(task) { Owner = this };
        logWindow.ShowDialog();
    }
}
