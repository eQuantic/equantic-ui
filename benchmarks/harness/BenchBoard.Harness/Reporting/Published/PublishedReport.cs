namespace BenchBoard.Harness.Reporting.Published;

/// <summary>
/// <c>REPORT.json</c>: what <c>REPORT.md</c> says, for a program to read (the site's benchmark page). Every table the
/// report has is here with each figure's unit and state, and the file of no run says <see cref="FigureState.Pending"/>
/// everywhere, as the report says <c>‹pending›</c>.
/// </summary>
/// <param name="Schema">The shape's version, which moves when a member is renamed or removed.</param>
/// <param name="State">Pending when no run is behind the file, measured when one is.</param>
/// <param name="Run">Which run it is.</param>
/// <param name="Profile">The main network and CPU profile, under which the loads were measured.</param>
/// <param name="Frameworks">The three, in the order every table lists them.</param>
/// <param name="Routes">The routes, in the order every table lists them.</param>
public sealed record PublishedReport(
    int Schema,
    FigureState State,
    RunFacts Run,
    ProfileFacts Profile,
    IReadOnlyList<FrameworkFacts> Frameworks,
    IReadOnlyList<string> Routes,
    IReadOnlyList<HeadlineRow> Headline,
    ParityFacts Parity,
    IReadOnlyList<BytesRow> Bytes,
    IReadOnlyList<ClickRow> FirstClick,
    IReadOnlyList<LatencyTable> Latency,
    MemoryTables Memory,
    IReadOnlyList<ContextRow> Context);
