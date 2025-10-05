using System.IO;
using System.Text.Json;

namespace WInSetupTool.Core.Utilities;

public class ProgressTracker
{
    private const string ProgressFolder = "Progress";
    private readonly string _progressFilePath;
    private HashSet<string> _completedTasks = new();

    public ProgressTracker(string configName)
    {
        // Use AppData for progress files (same location as configs)
        var appDataRoot = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "WInSetupTool");

        var progressDir = Path.Combine(appDataRoot, ProgressFolder);
        if (!Directory.Exists(progressDir))
        {
            Directory.CreateDirectory(progressDir);
        }

        _progressFilePath = Path.Combine(progressDir, $"{configName}.progress.json");
        LoadProgress();
    }

    private void LoadProgress()
    {
        if (!File.Exists(_progressFilePath))
        {
            _completedTasks = new HashSet<string>();
            return;
        }

        try
        {
            var json = File.ReadAllText(_progressFilePath);
            var data = JsonSerializer.Deserialize<ProgressData>(json);
            _completedTasks = data?.CompletedTaskIds?.ToHashSet() ?? new HashSet<string>();
        }
        catch
        {
            _completedTasks = new HashSet<string>();
        }
    }

    public void SaveProgress()
    {
        var data = new ProgressData
        {
            CompletedTaskIds = _completedTasks.ToList(),
            LastUpdated = DateTime.Now
        };

        var json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_progressFilePath, json);
    }

    public bool IsTaskCompleted(string taskId)
    {
        return _completedTasks.Contains(taskId);
    }

    public void MarkTaskCompleted(string taskId)
    {
        _completedTasks.Add(taskId);
        SaveProgress();
    }

    public void ClearProgress()
    {
        _completedTasks.Clear();
        SaveProgress();
    }

    public int GetCompletedCount()
    {
        return _completedTasks.Count;
    }
}

public class ProgressData
{
    public List<string> CompletedTaskIds { get; set; } = new();
    public DateTime LastUpdated { get; set; }
}
