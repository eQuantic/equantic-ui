using BenchBoard.Harness.Frameworks;
using BenchBoard.Harness.Results;

namespace BenchBoard.Harness.Cli;

/// <summary>Writes <c>ENVIRONMENT.md</c>: the OS, CPU, RAM and every version the run depended on.</summary>
public sealed class EnvironmentMarkdown
{
    public string Render(EnvironmentInfo environment, RunMetadata run) => $"""
        # Environment of run {run.RunId}

        Written by the harness at the start of the run.

        | | |
        |---|---|
        | Run | {run.RunId} ({(run.Quick ? "quick: a smoke run, not publishable" : "main run")}) |
        | Started | {run.StartedAt:yyyy-MM-dd HH:mm:ss} UTC |
        | Where it ran | {environment.Runner} |
        | OS | {environment.Os} |
        | CPU | {environment.Cpu} |
        | Logical cores | {environment.Cores} |
        | RAM | {environment.RamBytes / (1024.0 * 1024 * 1024):N1} GB |
        | .NET SDK | {environment.DotnetSdk} |
        | .NET runtime | {environment.DotnetRuntime} |
        | Browser | {environment.Browser} |
        | Playwright | {environment.Playwright} |
        | YARP (the proxy) | {environment.Yarp} |
        | eQuantic.UI | {environment.EquanticUi} at commit {run.Commit}{(run.ReleaseTag is null ? " (not a release tag)" : $", release {run.ReleaseTag}")} |
        | Line counter | {environment.Cloc} |
        | Seed of the data | {run.Seed} |
        | Rounds | {run.Rounds}, the first is the warm-up; {run.DetailRounds} also measure interactions and memory |
        | Network profile | weak 4G: {NetworkProfile.Weak4G.Description} |
        | Proxy | one, over TLS and HTTP/2 with a local development certificate, its own compression off |
        """;
}
