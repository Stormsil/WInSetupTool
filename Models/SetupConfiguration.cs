using System.Text.Json;
using System.Text.Json.Serialization;

namespace WInSetupTool.Models;

public class SetupConfiguration
{
    [JsonPropertyName("version")]
    public string Version { get; set; } = "1.0";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "Windows Setup";

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("action_groups")]
    public List<ActionGroupConfig> ActionGroups { get; set; } = new();

    [JsonPropertyName("settings")]
    public SetupSettings Settings { get; set; } = new();
}

public class SetupSettings
{
    [JsonPropertyName("auto_start")]
    public bool AutoStart { get; set; } = false;

    [JsonPropertyName("minimize_on_start")]
    public bool MinimizeOnStart { get; set; } = false;

    [JsonPropertyName("continue_on_error")]
    public bool ContinueOnError { get; set; } = true;

    [JsonPropertyName("create_restore_point")]
    public bool CreateRestorePoint { get; set; } = false;

    [JsonPropertyName("installer_base_path")]
    public string InstallerBasePath { get; set; } = ".\\Installers";

    [JsonPropertyName("log_path")]
    public string LogPath { get; set; } = ".\\Logs";
}

public class ActionGroupConfig
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("order")]
    public int Order { get; set; }

    [JsonPropertyName("tasks")]
    public List<TaskConfig> Tasks { get; set; } = new();
}

public class TaskConfig
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("timeout")]
    public int? Timeout { get; set; } = 300; // Default 300 seconds

    [JsonPropertyName("validation")]
    public ValidationConfig? Validation { get; set; }

    [JsonPropertyName("parameters")]
    public Dictionary<string, JsonElement>? Parameters { get; set; }
}

public class ValidationConfig
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "none"; // none, file_exists, registry_value, exit_code, file_content, internet_connection

    [JsonPropertyName("target")]
    public string? Target { get; set; } // Path to file, registry key, etc.

    [JsonPropertyName("expected_value")]
    public string? ExpectedValue { get; set; }

    [JsonPropertyName("retry_count")]
    public int RetryCount { get; set; } = 0;

    [JsonPropertyName("retry_delay")]
    public int RetryDelay { get; set; } = 1000; // ms

    [JsonPropertyName("parameters")]
    public Dictionary<string, JsonElement>? Parameters { get; set; }
}
