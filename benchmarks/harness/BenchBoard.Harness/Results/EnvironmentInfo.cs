namespace BenchBoard.Harness.Results;

/// <summary>The machine and the versions a run happened on, which <c>ENVIRONMENT.md</c> states and the report quotes.</summary>
public sealed record EnvironmentInfo(
    string Os,
    string Cpu,
    int Cores,
    long RamBytes,
    string DotnetSdk,
    string DotnetRuntime,
    string Browser,
    string Playwright,
    string Yarp,
    string EquanticUi,
    string Cloc,
    string Runner);
