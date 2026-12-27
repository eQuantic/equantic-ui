namespace BenchBoard.Harness.Frameworks;

/// <summary>One of the three implementations of BenchBoard: the app a run serves, and its source.</summary>
/// <param name="Id">The short name every file and table uses.</param>
/// <param name="Name">The name a reader sees.</param>
/// <param name="Host">The host name the proxy routes to it.</param>
/// <param name="Port">The local port the app itself listens on behind the proxy.</param>
/// <param name="Project">The app's project, relative to <c>benchmarks/apps</c>.</param>
/// <param name="Assembly">The published entry assembly.</param>
/// <param name="Source">
/// The files of BenchBoard itself, relative to <c>benchmarks/apps</c>, which the lines of code count: the three pages, the
/// layout, the startup (the server's <c>Program.cs</c> and, where there is one, the browser's) and the stylesheet where
/// the visual target is written apart from the pages. The same set for all three, and never the template's scaffolding
/// the contract asks for none of (a reconnect modal, an error or not-found page, the root component, the router).
/// </param>
public sealed record Framework(string Id, string Name, string Host, int Port, string Project, string Assembly, IReadOnlyList<string> Source)
    : ServedApp(Id, Name, Host, Port, Assembly);
