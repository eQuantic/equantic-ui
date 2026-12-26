namespace HydrationSite.Sections;

/// <summary>What a search of the customers answered.</summary>
/// <param name="Names">The customers whose name holds the word.</param>
/// <param name="Stopped">How many searches this server has stopped because the page asked about another word.</param>
public sealed record CustomersFound(string[] Names, int Stopped);
