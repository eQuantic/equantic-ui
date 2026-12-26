namespace eQuantic.UI.Compiler.Services;

/// <summary>What of the runtime's set answers an interface of the SDK's in a browser, as the set's manifest says it.</summary>
/// <param name="Realization">The class, which a page that asks for the interface builds and imports (#2340).</param>
/// <param name="File">The file of the set the class is written into, by its path in the set's folder: the class's entry, or
/// the chunk it shares with a module of the library that asks for the interface itself (#2967).</param>
public sealed record RuntimeCapability(string Realization, string File);
