using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Cli;

/// <summary>Reads the machine and every version a run depends on, so the run can say exactly what it ran on.</summary>
public sealed class EnvironmentCollector(string repository, string artifacts)
{
    private readonly ToolProbe _tools = new(repository);

    public EnvironmentInfo Collect(string browserVersion) => new(
        RuntimeInformation.OSDescription,
        Cpu(),
        Environment.ProcessorCount,
        Ram(),
        _tools.Output("dotnet", "--version") ?? "unknown",
        RuntimeInformation.FrameworkDescription,
        $"Chromium {browserVersion}",
        typeof(Microsoft.Playwright.IPage).Assembly.GetName().Version?.ToString(3) ?? "unknown",
        YarpVersion(),
        EquanticVersion(),
        _tools.Output("cloc", "--version") is { } cloc ? $"cloc {cloc}" : "not installed",
        Runner());

    private string Cpu()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) return _tools.Output("sysctl", "-n", "machdep.cpu.brand_string") ?? "unknown";
        if (File.Exists("/proc/cpuinfo"))
        {
            var line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(candidate => candidate.StartsWith("model name", StringComparison.Ordinal));
            if (line is not null) return line[(line.IndexOf(':') + 1)..].Trim();
        }

        return "unknown";
    }

    private long Ram()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) return long.TryParse(_tools.Output("sysctl", "-n", "hw.memsize"), out var bytes) ? bytes : 0;
        if (File.Exists("/proc/meminfo"))
        {
            var line = File.ReadLines("/proc/meminfo").FirstOrDefault(candidate => candidate.StartsWith("MemTotal", StringComparison.Ordinal));
            if (line is not null) return long.Parse(Regex.Match(line, @"\d+").Value) * 1024;
        }

        return 0;
    }

    private string YarpVersion()
    {
        var file = Path.Combine(artifacts, "proxy", "Yarp.ReverseProxy.dll");
        return File.Exists(file) ? System.Diagnostics.FileVersionInfo.GetVersionInfo(file).ProductVersion?.Split('+')[0] ?? "unknown" : "unknown";
    }

    private string EquanticVersion()
    {
        var props = Path.Combine(repository, "Directory.Build.props");
        if (!File.Exists(props)) return "unknown";
        var match = Regex.Match(File.ReadAllText(props), "<Version>(.+?)</Version>");
        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static string Runner() =>
        Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true"
            ? $"GitHub-hosted runner ({Environment.GetEnvironmentVariable("RUNNER_OS")} {Environment.GetEnvironmentVariable("RUNNER_ARCH")})"
            : "a person's machine (exploratory)";
}
