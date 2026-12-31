using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// WHERE A NUMBER CROSSES AS ITSELF, THE TWIN MAKES IT THE VALUE C# MADE (#2418). A conversion from a number marked
/// <c>[ConversionPassesThrough]</c> (<c>SizeValue</c> from a float, <c>TileLength</c> from one) is not called in the
/// browser: eqc hands the twin the number, and the attribute's reason says the twin normalizes it. A twin that held the
/// number instead built a canvas of 96 as one that fills, which only a page with such a canvas, run in a browser,
/// showed (#2407).
/// <para>
/// The seams are DERIVED, never listed: every public constructor parameter and every settable property of a vocabulary
/// type whose type is the target of such a conversion, the two ways a number reaches a twin, as an argument or in the
/// config an initializer is written into. Each must name a test in <c>size-seams.spec.ts</c>, or a line of the table in
/// <c>distance-seams.spec.ts</c>, which build the twin as eqc builds it and hold what it keeps to the value, so a member
/// added tomorrow fails here until the browser's side of it is proven.
/// </para>
/// </summary>
public class SizeSeamsTests
{
    private static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private static string Runtime => Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src");

    private static readonly Assembly Vocabulary = typeof(VisualNode).Assembly;

    private static bool IsNumber(Type type) =>
        type == typeof(float) || type == typeof(double) || type == typeof(int) || type == typeof(long);

    /// <summary>The types a number crosses into as itself: the target of every conversion from a number that says it
    /// passes through.</summary>
    private static HashSet<Type> PassThroughTargets() =>
        Vocabulary.GetExportedTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(method => method.Name is "op_Implicit" or "op_Explicit"
                && method.GetCustomAttribute<ConversionPassesThroughAttribute>() is not null
                && IsNumber(method.GetParameters()[0].ParameterType))
            .Select(method => method.ReturnType)
            .ToHashSet();

    /// <summary>Each member a number reaches a twin through: <c>Type(parameter)</c> for a constructor's, and
    /// <c>Type.Property</c> for one an initializer sets.</summary>
    private static IEnumerable<string> Seams(HashSet<Type> targets)
    {
        bool Takes(Type type) => targets.Contains(Nullable.GetUnderlyingType(type) ?? type);
        foreach (var type in Vocabulary.GetExportedTypes().Where(type => !targets.Contains(type)))
        {
            foreach (var parameter in type.GetConstructors().SelectMany(ctor => ctor.GetParameters())
                .Where(parameter => Takes(parameter.ParameterType)))
                yield return $"{type.Name}({parameter.Name})";
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(property => property.SetMethod is { IsPublic: true } && Takes(property.PropertyType)))
                yield return $"{type.Name}.{property.Name}";
        }
    }

    [Fact]
    public void EverySizeSeam_IsProvenToHoldTheValueCSharpMade()
    {
        var targets = PassThroughTargets();
        targets.Should().Contain([typeof(SizeValue), typeof(TileLength), typeof(Space)],
            "the scan must reach the conversions it exists for, or the check below holds on nothing");
        var seams = Seams(targets).Distinct().Order(StringComparer.Ordinal).ToList();
        seams.Should().Contain(["Canvas(width)", "BoxStyle.Width"],
            "the scan must reach the seam that went wrong (#2407) and one an initializer sets, or the check below holds on nothing");

        var spec = File.ReadAllText(Path.Combine(Runtime, "shared", "size-seams.spec.ts"));
        var distances = File.ReadAllText(Path.Combine(Runtime, "shared", "distance-seams.spec.ts"));
        var proven = Regex.Matches(spec, @"\bit\('([^']+)'")
            .Concat(Regex.Matches(distances, @"^  '([^']+)': \(dp\) =>", RegexOptions.Multiline))
            .Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);

        // The names are said in the reason as well: a collection's failure names only its first item. Both lists in one
        // run, so a renamed member is read as the case it lost and the case it left.
        using var scope = new AssertionScope();
        var unproven = seams.Where(seam => !proven.Contains(seam)).ToList();
        unproven.Should().BeEmpty(
            "a number reaches each of {0} as itself: normalize it in the twin, from its constructor and from its "
            + "config, and prove it with an `it('<seam>')` in src/eQuantic.UI.Runtime/src/shared/size-seams.spec.ts, or a "
            + "distance with a line of distance-seams.spec.ts",
            string.Join(", ", unproven));
        var stale = proven.Where(test => !seams.Contains(test)).Order(StringComparer.Ordinal).ToList();
        stale.Should().BeEmpty("a test in size-seams.spec.ts or distance-seams.spec.ts names a seam the vocabulary no longer has: {0}",
            string.Join(", ", stale));
    }
}
