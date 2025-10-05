using System.IO;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

public class FileContentValidator : ITaskValidator
{
    private readonly ValidationConfig _config;

    public FileContentValidator(ValidationConfig config)
    {
        _config = config;
    }

    public async Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        if (string.IsNullOrEmpty(_config.Target))
            return ValidationResult.Failure("File path not specified");

        var expandedPath = Environment.ExpandEnvironmentVariables(_config.Target);

        for (int i = 0; i <= _config.RetryCount; i++)
        {
            if (File.Exists(expandedPath))
            {
                var content = await File.ReadAllTextAsync(expandedPath);

                if (string.IsNullOrEmpty(_config.ExpectedValue))
                    return ValidationResult.Success($"File contains: {content.Substring(0, Math.Min(50, content.Length))}...");

                if (content.Contains(_config.ExpectedValue))
                    return ValidationResult.Success($"File contains expected value: {_config.ExpectedValue}");
            }

            if (i < _config.RetryCount)
                await Task.Delay(_config.RetryDelay);
        }

        return ValidationResult.Failure($"File does not contain expected value or does not exist: {expandedPath}");
    }
}
