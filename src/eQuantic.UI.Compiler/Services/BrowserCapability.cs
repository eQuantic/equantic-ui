namespace eQuantic.UI.Compiler.Services;

/// <summary>What answers an interface of the SDK's in a browser (#2340).</summary>
/// <param name="Interface">The interface's simple name, which a page asks for it by (<c>ICamera</c>).</param>
/// <param name="Module">The runtime's module that answers it, a path under its <c>src/</c> with no extension.</param>
/// <param name="Realization">The class in that module, which is also the name of its entry in the runtime's set.</param>
public sealed record BrowserCapability(string Interface, string Module, string Realization);
