namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>What one of the provider's operations answered: its result, its test position and its hint, by the
/// hint's .NET name.</summary>
public readonly record struct MaskOutcome(bool Ok, int TestPosition, string Hint);
