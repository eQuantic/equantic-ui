using System.Text.RegularExpressions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The runtime's HAND-WRITTEN mirrors of the vocabulary: the core files, and the module of every node class
/// whose lowering rides it (#2197). The second set is read from the lowering's table, where each deferred kind names
/// its owner (<c>deferredTo('shared/code-surface-node')</c>), never listed here: a kind deferred tomorrow is read by
/// every guard that reads the mirrors, with no list to remember. The transpiled modules are not mirrors: they are
/// emitted from the C# they mirror and cannot disagree with it.
/// </summary>
internal static class HandWrittenMirrors
{
    private static readonly string[] Core = ["vocabulary.ts", "icon-glyph.ts", "value-types.ts", "transition-spec.ts", "primitive-values.ts",
        "route-values.ts"];

    private static readonly Regex Owner = new(@"deferredTo\('shared/(?<module>[a-z0-9-]+)'\)", RegexOptions.Compiled);

    /// <summary>Every mirror's path under <paramref name="repoRoot"/>, the core first, then each owner once, in order.</summary>
    public static string[] Paths(string repoRoot)
    {
        var shared = Path.Combine(repoRoot, "src", "eQuantic.UI.Runtime", "src", "shared");
        var owners = Owner.Matches(File.ReadAllText(Path.Combine(shared, "lowering", "strategies.ts")))
            .Select(match => match.Groups["module"].Value + ".ts")
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        if (owners.Count == 0)
            throw new InvalidOperationException("The lowering's table names no deferred owner: the mirrors would be read without the node classes that left vocabulary.ts.");
        return Core.Concat(owners).Select(name => Path.Combine(shared, name)).ToArray();
    }
}
