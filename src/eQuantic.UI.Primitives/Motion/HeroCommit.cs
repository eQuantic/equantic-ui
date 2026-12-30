namespace eQuantic.UI.Primitives;

/// <summary>What <see cref="HeroFlights.Commit"/> decided: the flights that start with the commit, and those it ended
/// because the Hero they were going to left the tree.</summary>
[TwinIsTranspiled]
public sealed record HeroCommit(IReadOnlyList<HeroFlight> Started, IReadOnlyList<HeroFlight> Ended);
