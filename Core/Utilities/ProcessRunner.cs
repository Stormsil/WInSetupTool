using System.Diagnostics;

namespace WInSetupTool.Core.Utilities;

public class ProcessRunner
{
    public async Task<ProcessResult> RunAsync(string fileName, string arguments = "", bool runAsAdmin = false, int timeoutMs = 300000)
    {
        var result = new ProcessResult();

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (runAsAdmin)
            {
                startInfo.Verb = "runas";
                startInfo.UseShellExecute = true;
                startInfo.RedirectStandardOutput = false;
                startInfo.RedirectStandardError = false;
            }

            using var process = new Process { StartInfo = startInfo };

            var outputBuilder = new System.Text.StringBuilder();
            var errorBuilder = new System.Text.StringBuilder();

            if (!runAsAdmin)
            {
                process.OutputDataReceived += (sender, e) =>
                {
                    if (e.Data != null)
                        outputBuilder.AppendLine(e.Data);
                };

                process.ErrorDataReceived += (sender, e) =>
                {
                    if (e.Data != null)
                        errorBuilder.AppendLine(e.Data);
                };
            }

            process.Start();

            if (!runAsAdmin)
            {
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
            }

            var completed = await Task.Run(() => process.WaitForExit(timeoutMs));

            if (!completed)
            {
                process.Kill();
                result.Success = false;
                result.Error = "Process timed out";
                return result;
            }

            result.ExitCode = process.ExitCode;
            result.Success = process.ExitCode == 0;

            if (!runAsAdmin)
            {
                result.Output = outputBuilder.ToString();
                result.Error = errorBuilder.ToString();
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
        }

        return result;
    }

    public bool IsProcessRunning(string processName)
    {
        return Process.GetProcessesByName(processName).Length > 0;
    }

    public void KillProcess(string processName)
    {
        foreach (var process in Process.GetProcessesByName(processName))
        {
            try
            {
                process.Kill();
            }
            catch
            {
                // Ignore
            }
        }
    }
}

public class ProcessResult
{
    public bool Success { get; set; }
    public int ExitCode { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}
