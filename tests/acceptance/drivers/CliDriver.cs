using System;
using System.Collections.Generic;
using System.Diagnostics;   // the one forbidden import lives ONLY in the driver layer

namespace Microsoft.eShopWeb.Acceptance.Drivers;

// cli-shape seeded driver: spawns the SUT binary and observes exit code,
// stdout, and stderr - the ONLY class in acceptance/ allowed to import
// System.Diagnostics.Process.
public sealed class CliDriver : IAcceptanceDriver
{
    private readonly string _binary;

    public CliDriver(string binary)
    {
        _binary = binary;
    }

    // Passive probe: run the binary with the given argument string.
    public Result Fetch(string target)
    {
        return Run(target);
    }

    // Active named operation: `action` is the subcommand; parameters["args"]
    // appends extra arguments.
    public Result Exec(string action, IReadOnlyDictionary<string, object> parameters)
    {
        object extra;
        var arguments = parameters != null && parameters.TryGetValue("args", out extra) && extra != null
            ? action + " " + extra
            : action;
        return Run(arguments);
    }

    private Result Run(string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = _binary,
            Arguments = arguments ?? string.Empty,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        using (var process = Process.Start(startInfo))
        {
            // Read stderr asynchronously while stdout is drained on this
            // thread: reading both streams sequentially deadlocks when the
            // child fills the undrained pipe's buffer (documented on
            // ProcessStartInfo.RedirectStandardOutput).
            var stderrTask = process.StandardError.ReadToEndAsync();
            var stdout = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            var stderr = stderrTask.GetAwaiter().GetResult();
            var observation = new Dictionary<string, object>
            {
                ["kind"] = "cli",
                ["exit_code"] = process.ExitCode,
                ["stdout"] = stdout,
                ["stderr"] = stderr,
            };
            return new Result(process.ExitCode == 0, observation);
        }
    }
}
