using System.Diagnostics;
using System.Security.Principal;
using System.Text;

namespace Barrier.Windows.Services;

/// <summary>
/// Performs read-only diagnostics. This class never changes AppLocker policy,
/// service configuration, registry values, or user accounts.
/// </summary>
public static class AppLockerReadinessChecker
{
    public static string CreateReport()
    {
        var report = new StringBuilder();
        report.AppendLine("WINDOWS APPLICATION-CONTROL READINESS");
        report.AppendLine($"Windows: {Environment.OSVersion.Version}");
        report.AppendLine($"Account: {WindowsIdentity.GetCurrent().Name}");

        var isAdministrator = new WindowsPrincipal(WindowsIdentity.GetCurrent())
            .IsInRole(WindowsBuiltInRole.Administrator);
        report.AppendLine($"Current account is administrator: {(isAdministrator ? "YES" : "NO")}");

        if (isAdministrator)
        {
            report.AppendLine("SECURITY LIMITATION: AppLocker default rules commonly allow local Administrators to run applications.");
            report.AppendLine("Barrier will not claim an enforceable allowlist for this administrator account.");
            report.AppendLine("A standard, non-administrator session account is required for the planned allowlist model.");
        }

        report.AppendLine();
        report.AppendLine("Application Identity service (AppIDSvc):");
        report.AppendLine(RunReadOnlyCommand("sc.exe", "query AppIDSvc"));

        report.AppendLine();
        report.AppendLine("Effective AppLocker policy query:");
        report.AppendLine(RunReadOnlyPowerShell(
            "$ErrorActionPreference = 'Stop'; " +
            "if (Get-Command Get-AppLockerPolicy -ErrorAction SilentlyContinue) { " +
            "$p = Get-AppLockerPolicy -Effective -Xml; " +
            "if ([string]::IsNullOrWhiteSpace($p)) { 'No effective policy XML returned.' } " +
            "else { [xml]$x = $p; " +
            "$collections = @($x.AppLockerPolicy.RuleCollection); " +
            "'Policy XML available. Rule collections: ' + $collections.Count; " +
            "foreach ($c in $collections) { $rules = @($c.ChildNodes).Count; " +
            "'Collection=' + $c.Type + '; EnforcementMode=' + $c.EnforcementMode + '; Rules=' + $rules } } " +
            "} else { 'Get-AppLockerPolicy cmdlet is unavailable.' }"));

        report.AppendLine();
        report.AppendLine("DIAGNOSTIC ONLY: No policy or Windows setting was changed.");
        report.AppendLine("This report does not prove that application enforcement is active or tamper-resistant.");
        return report.ToString();
    }

    private static string RunReadOnlyCommand(string fileName, string arguments)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(10000))
            {
                process.Kill(entireProcessTree: true);
                return "Command timed out.";
            }
            return string.IsNullOrWhiteSpace(output)
                ? (string.IsNullOrWhiteSpace(error) ? $"Command exited with code {process.ExitCode}." : error.Trim())
                : output.Trim();
        }
        catch (Exception ex)
        {
            return $"Unable to query service: {ex.Message}";
        }
    }

    private static string RunReadOnlyPowerShell(string command)
    {
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + command.Replace("\"", "\\\"") + "\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            if (!process.WaitForExit(15000))
            {
                process.Kill(entireProcessTree: true);
                return "Policy query timed out.";
            }
            return string.IsNullOrWhiteSpace(output)
                ? (string.IsNullOrWhiteSpace(error) ? $"Query exited with code {process.ExitCode}." : error.Trim())
                : output.Trim();
        }
        catch (Exception ex)
        {
            return $"Unable to query effective policy: {ex.Message}";
        }
    }
}
