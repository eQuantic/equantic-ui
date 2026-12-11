namespace BenchBoard.Harness.Frameworks;

/// <summary>The three implementations of BenchBoard, in the order the report lists them.</summary>
public sealed class FrameworkCatalog
{
    public IReadOnlyList<Framework> All { get; } =
    [
        new("equantic-ui", "eQuantic.UI", "equantic-ui.localhost", 5101, "equantic-ui", "BenchBoard.dll"),
        new("blazor-server", "Blazor Server", "blazor-server.localhost", 5102, "blazor-server", "BenchBoard.BlazorServer.dll"),
        new("blazor-webassembly", "Blazor WebAssembly", "blazor-webassembly.localhost", 5103, "blazor-webassembly/BenchBoard.BlazorWebAssembly", "BenchBoard.BlazorWebAssembly.dll"),
    ];

    public Framework Get(string id) => All.Single(framework => framework.Id == id);
}
