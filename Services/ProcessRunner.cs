using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Phoebus.Setup.Services;

public interface IProcessRunner
{
    Task<ProcessRunResult> RunAsync(
        string fileName,
        IEnumerable<string> arguments,
        CancellationToken cancellationToken = default);
}

public sealed record ProcessRunResult(int ExitCode, string StdOut, string StdErr)
{
    public bool IsSuccess => ExitCode == 0;
}

public class ProcessRunner(ILogger<ProcessRunner> logger) : IProcessRunner
{
    private readonly ILogger<ProcessRunner> _logger = logger;

    public async Task<ProcessRunResult> RunAsync(
        string fileName,
        IEnumerable<string> arguments,
        CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        _logger.LogInformation("Running process: {FileName} {Arguments}", fileName, string.Join(" ", arguments));

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var stdOutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stdErrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var stdOut = await stdOutTask;
        var stdErr = await stdErrTask;

        _logger.LogInformation(
            "Process finished: {FileName} ExitCode={ExitCode}",
            fileName,
            process.ExitCode);

        if (!string.IsNullOrWhiteSpace(stdErr))
        {
            _logger.LogWarning("Process stderr: {StdErr}", stdErr);
        }

        return new ProcessRunResult(process.ExitCode, stdOut, stdErr);
    }
}
