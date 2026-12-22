namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>One line of a family's baseline: what the census names (<paramref name="Key"/>), the reason it is allowed to
/// stay, and its line number.</summary>
internal sealed record LookLine(string Key, string Reason, int Number);
