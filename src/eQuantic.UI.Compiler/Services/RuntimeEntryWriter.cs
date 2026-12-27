using eQuantic.UI.Codegen;

namespace eQuantic.UI.Compiler.Services;

/// <summary>
/// Writes the module the bundler takes as an entry of the runtime's set (#2196): a file that re-exports what the entry
/// holds, each from the module that declares it, so the entry's output carries exactly those exports and the bundler
/// splits what the entries share into chunks.
/// </summary>
internal sealed class RuntimeEntryWriter
{
    private readonly CodeWriter _writer = new();
    private readonly string _folder;

    /// <summary>An entry written into <paramref name="folder"/>, which its imports are named from.</summary>
    public RuntimeEntryWriter(string folder) => _folder = Path.GetFullPath(folder);

    /// <summary>Imports <paramref name="module"/> for what it reaches, and takes no name of it.</summary>
    public RuntimeEntryWriter Reach(string module)
    {
        _writer.AppendLine($"import '{Specifier(module)}';");
        return this;
    }

    /// <summary>Re-exports every name of <paramref name="module"/> (a module whose whole surface the entry is).</summary>
    public RuntimeEntryWriter ReExportAll(string module)
    {
        _writer.AppendLine($"export * from '{Specifier(module)}';");
        return this;
    }

    /// <summary>Re-exports <paramref name="name"/> from <paramref name="module"/>.</summary>
    public RuntimeEntryWriter ReExport(string name, string module)
    {
        _writer.AppendLine($"export {{ {name} }} from '{Specifier(module)}';");
        return this;
    }

    /// <summary>The module's text.</summary>
    public override string ToString() => _writer.ToString();

    /// <summary>
    /// A path as the import of it writes it: from the entry's own folder, as every module of the runtime names the
    /// modules it imports, with forward slashes whatever the host's separator is. An absolute path names on Windows a
    /// module the relative imports of the source do not, and the bundler then carried a module both ways, in two
    /// outputs and with two of its state.
    /// </summary>
    private string Specifier(string module)
    {
        var relative = Path.GetRelativePath(_folder, Path.GetFullPath(module)).Replace('\\', '/');
        if (Path.IsPathRooted(relative)) return relative;
        return relative.StartsWith("../", StringComparison.Ordinal) ? relative : "./" + relative;
    }
}
