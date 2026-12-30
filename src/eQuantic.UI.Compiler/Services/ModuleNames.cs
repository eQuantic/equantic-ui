namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Which type a module comes from, for a host that follows a module's imports back to the C# they name, as the visual editor
/// does. The name is not the type's own: a nested type's holds its owner's (<c>Outer$Inner</c>, #584), one in lower case takes a
/// <c>$</c> (<c>item$</c>, #2919), and a static class that holds no state is a module for each of its members
/// (<c>Prices$net</c>, #2196).
/// </summary>
internal static class ModuleNames
{
    /// <summary>
    /// The outermost type <paramref name="module"/> comes from, by the name C# gives it: no C# name holds a <c>$</c>, so it is
    /// what stands before the first.
    /// </summary>
    /// <param name="module">The name an import asks for.</param>
    public static string OutermostType(string module) => module.Split('$')[0];
}
