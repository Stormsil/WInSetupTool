using System.Net.NetworkInformation;
using WInSetupTool.Core.Interfaces;

namespace WInSetupTool.Core.Validation;

public class InternetConnectionValidator : ITaskValidator
{
    private readonly int _timeoutSeconds;
    private readonly int _retryIntervalMs;
    private readonly string _testHost;

    public InternetConnectionValidator(int timeoutSeconds = 60, int retryIntervalMs = 2000, string testHost = "8.8.8.8")
    {
        _timeoutSeconds = timeoutSeconds;
        _retryIntervalMs = retryIntervalMs;
        _testHost = testHost;
    }

    public async Task<ValidationResult> ValidateAsync(ValidationContext context)
    {
        var result = new ValidationResult();
        var startTime = DateTime.Now;
        var endTime = startTime.AddSeconds(_timeoutSeconds);
        var attemptCount = 0;

        result.Message = $"Checking internet connection (timeout: {_timeoutSeconds}s)...";

        while (DateTime.Now < endTime)
        {
            attemptCount++;

            if (await CheckInternetConnectionAsync())
            {
                result.IsValid = true;
                result.Message = $"Internet connection established after {attemptCount} attempt(s) in {(DateTime.Now - startTime).TotalSeconds:F1} seconds";
                return result;
            }

            var remainingTime = (endTime - DateTime.Now).TotalSeconds;
            if (remainingTime > 0)
            {
                result.Message = $"Waiting for internet connection... (attempt {attemptCount}, {remainingTime:F0}s remaining)";
                await Task.Delay(_retryIntervalMs);
            }
        }

        result.IsValid = false;
        result.Message = $"Internet connection not available after {attemptCount} attempts in {_timeoutSeconds} seconds";

        return result;
    }

    private async Task<bool> CheckInternetConnectionAsync()
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(_testHost, 3000); // 3 second timeout per ping
            return reply.Status == IPStatus.Success;
        }
        catch
        {
            return false;
        }
    }
}
