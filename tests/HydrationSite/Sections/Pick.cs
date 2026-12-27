namespace HydrationSite.Sections;

/// <summary>Something a reader may press, with what the press runs.</summary>
public sealed record Pick(string Label, Action Run);
