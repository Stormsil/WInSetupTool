using System.IO;
using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

public class FileExistsValidator : ITaskValidator
{
    private readonly ValidationConfig _config;

    public FileExistsValidator(ValidationConfig config)
    {
        _config = config;
    }

    public async Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        if (string.IsNullOrEmpty(_config.Target))
            return ValidationResult.Failure("File path not specified in validation config");

        var expandedPath = Environment.ExpandEnvironmentVariables(_config.Target);

        for (int i = 0; i <= _config.RetryCount; i++)
        {
            if (File.Exists(expandedPath))
                return ValidationResult.Success($"File exists: {expandedPath}");

            if (i < _config.RetryCount)
                await Task.Delay(_config.RetryDelay);
        }

        return ValidationResult.Failure($"File does not exist: {expandedPath}");
    }
}
