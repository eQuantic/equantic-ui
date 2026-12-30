using System.Text.RegularExpressions;
using eQuantic.UI.Tests;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// Runs the script a preview loads, over stand-ins for what it takes of the runtime. A name declared twice, a class ahead of what it extends
/// or an import of nothing stops a script before its first line, and the text of it reads as well as a script that runs.
/// </summary>
internal static class PreviewScript
{
    private static readonly Regex Taken = new(@"^import\s*\{([^}]*)\}\s*from\s*""(@equantic/runtime[^""]*)"";$", RegexOptions.Multiline);

    /// <summary>Why the preview could not mount <paramref name="className"/> of <paramref name="script"/>, or nothing where it could.</summary>
    public static string Stops(string script, string? className)
    {
        var at = Directory.CreateTempSubdirectory("eq-script-").FullName;
        try
        {
            var names = Taken.Matches(script).SelectMany(import => import.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                .Select(name => name.Split(' ')[0]).Distinct(StringComparer.Ordinal);
            // A stand-in is a class, a function and an object of anything.
            File.WriteAllText(Path.Combine(at, "runtime.mjs"),
                "const any = () => { const it = new Proxy(function () {}, { get: (of, key) => key === 'prototype' ? of.prototype : key === Symbol.toPrimitive ? () => '' : it, apply: () => it }); return it; };\n"
                + string.Concat(names.Select(name => $"const {name}$ = any(); export {{ {name}$ as {name} }};\n")));
            File.WriteAllText(Path.Combine(at, "page.mjs"), Taken.Replace(script, "import {$1} from \"./runtime.mjs\";"));
            File.WriteAllText(Path.Combine(at, "mount.mjs"), $"const loaded = await import('./page.mjs'); if (typeof loaded['{className}'] !== 'function') throw new Error('nothing of the name to mount');");
            var (code, output, error) = ChildProcess.Run(EmbeddedBun.Program(Root)!, ["run", Path.Combine(at, "mount.mjs")], TimeSpan.FromMinutes(2));
            return code == 0 ? "" : output + error;
        }
        finally
        {
            Directory.Delete(at, recursive: true);
        }
    }

    private static string Root { get; } = Above(new DirectoryInfo(AppContext.BaseDirectory));

    private static string Above(DirectoryInfo at) => Directory.Exists(Path.Combine(at.FullName, "src", "eQuantic.UI.Runtime")) ? at.FullName
        : Above(at.Parent ?? throw new InvalidOperationException("the tests run inside the repository"));
}
