using WInSetupTool.Core.Interfaces;
using WInSetupTool.Models;

namespace WInSetupTool.Core.Validation;

public class ExitCodeValidator : ITaskValidator
{
    private readonly ValidationConfig _config;

    public ExitCodeValidator(ValidationConfig config)
    {
        _config = config;
    }

    public Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        if (!context.ExitCode.HasValue)
            return Task.FromResult(ValidationResult.Failure("No exit code available"));

        var expectedCode = string.IsNullOrEmpty(_config.ExpectedValue) ? 0 : int.Parse(_config.ExpectedValue);

        if (context.ExitCode.Value == expectedCode)
            return Task.FromResult(ValidationResult.Success($"Exit code matches: {expectedCode}"));

        return Task.FromResult(ValidationResult.Failure($"Exit code {context.ExitCode.Value} does not match expected {expectedCode}"));
    }
}
