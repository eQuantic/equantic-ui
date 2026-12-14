namespace BenchBoard.Harness.Frameworks;

/// <summary>The three implementations of BenchBoard, in the order the report lists them.</summary>
public sealed class FrameworkCatalog
{
    public IReadOnlyList<Framework> All { get; } =
    [
        new("equantic-ui", "eQuantic.UI", "equantic-ui.localhost", 5101, "equantic-ui", "BenchBoard.dll",
        [
            "equantic-ui/Pages/ItemsPage.cs", "equantic-ui/Pages/GridPage.cs", "equantic-ui/Pages/FormPage.cs",
            "equantic-ui/Components/AppFrame.cs",
            "equantic-ui/Program.cs",
        ]),
        new("blazor-server", "Blazor Server", "blazor-server.localhost", 5102, "blazor-server", "BenchBoard.BlazorServer.dll",
        [
            "blazor-server/Components/Pages/Home.razor", "blazor-server/Components/Pages/Grid.razor", "blazor-server/Components/Pages/Form.razor",
            "blazor-server/Components/Layout/MainLayout.razor",
            "blazor-server/Program.cs",
            "blazor-server/wwwroot/app.css",
        ]),
        new("blazor-webassembly", "Blazor WebAssembly", "blazor-webassembly.localhost", 5103, "blazor-webassembly/BenchBoard.BlazorWebAssembly", "BenchBoard.BlazorWebAssembly.dll",
        [
            "blazor-webassembly/BenchBoard.BlazorWebAssembly.Client/Pages/Home.razor",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly.Client/Pages/Grid.razor",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly.Client/Pages/Form.razor",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly.Client/Layout/MainLayout.razor",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly/Program.cs",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly.Client/Program.cs",
            "blazor-webassembly/BenchBoard.BlazorWebAssembly/wwwroot/app.css",
        ]),
    ];

    public Framework Get(string id) => All.Single(framework => framework.Id == id);
}
