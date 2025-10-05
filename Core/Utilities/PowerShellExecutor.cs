using System.Management.Automation;
using System.Text;

namespace WInSetupTool.Core.Utilities;

public class PowerShellExecutor
{
    public async Task<PowerShellResult> ExecuteAsync(string script, bool asAdmin = false)
    {
        return await Task.Run(() =>
        {
            var result = new PowerShellResult();
            var output = new StringBuilder();
            var errors = new StringBuilder();

            try
            {
                using var ps = System.Management.Automation.PowerShell.Create();

                if (asAdmin)
                {
                    ps.AddScript("if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Requires administrator privileges' }");
                }

                ps.AddScript(script);

                var psOutput = ps.Invoke();

                foreach (var item in psOutput)
                {
                    output.AppendLine(item?.ToString());
                }

                foreach (var error in ps.Streams.Error)
                {
                    errors.AppendLine(error.ToString());
                }

                result.Success = ps.Streams.Error.Count == 0;
                result.Output = output.ToString();
                result.Error = errors.ToString();
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        });
    }

    public async Task<PowerShellResult> ExecuteCommandAsync(string command, Dictionary<string, object>? parameters = null)
    {
        return await Task.Run(() =>
        {
            var result = new PowerShellResult();
            var output = new StringBuilder();
            var errors = new StringBuilder();

            try
            {
                using var ps = System.Management.Automation.PowerShell.Create();
                ps.AddCommand(command);

                if (parameters != null)
                {
                    foreach (var param in parameters)
                    {
                        ps.AddParameter(param.Key, param.Value);
                    }
                }

                var psOutput = ps.Invoke();

                foreach (var item in psOutput)
                {
                    output.AppendLine(item?.ToString());
                }

                foreach (var error in ps.Streams.Error)
                {
                    errors.AppendLine(error.ToString());
                }

                result.Success = ps.Streams.Error.Count == 0;
                result.Output = output.ToString();
                result.Error = errors.ToString();
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.Error = ex.Message;
            }

            return result;
        });
    }
}

public class PowerShellResult
{
    public bool Success { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public int? ExitCode { get; set; } = 0; // Default to 0 for successful execution
}
