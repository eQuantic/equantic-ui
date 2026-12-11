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

    /// <summary>A path as the import of it writes it: forward slashes, whatever the host's separator is.</summary>
    private static string Specifier(string module) => module.Replace('\\', '/');
}
