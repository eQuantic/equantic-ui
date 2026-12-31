namespace eQuantic.UI.Tests;

/// <summary>
/// The assemblies of .NET an app compiles against, which its build hands eqc: the reference pack of the .NET SDK, beside the
/// runtime the tests run on. The tests compile against the runtime's own assemblies, where a type is in the one that holds it, and
/// a reference assembly names it where C# finds it: a <c>List&lt;T&gt;</c> is in <c>System.Private.CoreLib</c> in one and in
/// <c>System.Collections</c> in the other. What eqc decides by a type's assembly is asked over both.
/// </summary>
internal static class ReferencePack
{
    /// <summary>The folder of the runtime the tests run on, <c>shared/Microsoft.NETCore.App/10.0.9</c>.</summary>
    public static string Runtime { get; } = Path.GetDirectoryName(typeof(object).Assembly.Location)!;

    /// <summary>A pack of the runtime's major and minor, whose surface is the same in each. None there fails the test: an app
    /// builds with none.</summary>
    public static IReadOnlyList<string> Assemblies { get; } = Find();

    private static IReadOnlyList<string> Find()
    {
        var packs = Path.GetFullPath(Path.Combine(Runtime, "..", "..", "..", "packs", "Microsoft.NETCore.App.Ref"));
        var surface = $"net{Environment.Version.Major}.{Environment.Version.Minor}";
        var pack = Directory.EnumerateDirectories(packs)
            .Select(each => Path.Combine(each, "ref", surface))
            .FirstOrDefault(Directory.Exists) ?? throw new DirectoryNotFoundException($"No reference pack of {surface} under {packs}.");
        return [.. Directory.EnumerateFiles(pack, "*.dll")];
    }
}
