namespace BenchBoard.Harness.Reporting.Published;

/// <summary>The server's resident memory per connected session, with that many sessions connected, per framework.</summary>
public sealed record SessionRow(int Sessions, IReadOnlyList<FrameworkFigure> Frameworks);
