using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests.Coverage;

/// <summary>
/// A distance an app states is a <see cref="Space"/>: a step of the theme's scale, or a number of dp (#2448). A member typed
/// <c>float</c> takes the number and refuses the step, so a design on another grid moved every gap of a screen but that one.
/// <para>
/// This reads every public type of the vocabulary and of each component library, and names each property an app sets and each
/// constructor parameter that is a distance by its name and a number by its type. There is none, and no list of exceptions: a
/// member that is a size and not a distance is named as one.
/// </para>
/// </summary>
public partial class SpacingMembersAreSpacesTests
{
    /// <summary>A member's name ends in the distance it is, in its own case: <c>PositionInSet</c> is a place and no inset.</summary>
    [GeneratedRegex("(Gap|Padding|PaddingX|PaddingY|PaddingTop|PaddingBottom|PaddingStart|PaddingEnd|Inset|Indent|Margin|Gutter|Spacing|HeadingSpace|SubheadingSpace)$")]
    private static partial Regex ADistance();

    [Fact]
    public void ADistanceAnAppStates_IsASpace()
    {
        var found = Libraries().SelectMany(library => library.GetExportedTypes()).SelectMany(Stated)
            .Where(member => ADistance().IsMatch(member.Name) && IsANumber(member.Type))
            .Select(member => $"{member.Owner}.{member.Name}").Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

        string.Join("\n", found).Should().BeEmpty("a distance is typed Space, so it takes a step of the theme's scale and a bare number alike");
    }

    /// <summary>The ladders a slot holds for a distance are of spaces too, which no member's own type says.</summary>
    [Fact]
    public void ALadderOfDistances_HoldsSpaces() =>
        string.Join("\n", Libraries().SelectMany(library => library.GetExportedTypes()).SelectMany(Stated)
            .Where(member => ADistance().IsMatch(member.Name) && (member.Type == typeof(SizeLadder) || member.Type == typeof(DensityLadder) || member.Type == typeof(DensityPair)))
            .Select(member => $"{member.Owner}.{member.Name}")).Should().BeEmpty("SpaceLadder and SpaceDensityLadder are a distance's");

    [Fact]
    public void TheGuard_SeesTheMembersItIsAbout() =>
        Libraries().SelectMany(library => library.GetExportedTypes()).SelectMany(Stated)
            .Count(member => ADistance().IsMatch(member.Name) && (Nullable.GetUnderlyingType(member.Type) ?? member.Type) == typeof(Space))
            .Should().BeGreaterThan(80, "the slots alone hold close to seventy");

    /// <summary>What an app may state of <paramref name="type"/>: a property it sets, and a parameter it hands a constructor.</summary>
    private static IEnumerable<(string Owner, string Name, Type Type)> Stated(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(property => property.SetMethod is { IsPublic: true })
            .Select(property => (type.Name, property.Name, property.PropertyType))
            .Concat(type.GetConstructors().SelectMany(constructor => constructor.GetParameters())
                .Select(parameter => (type.Name, char.ToUpperInvariant(parameter.Name![0]) + parameter.Name[1..], parameter.ParameterType)));

    private static bool IsANumber(Type type) => (Nullable.GetUnderlyingType(type) ?? type) is var number
        && (number == typeof(float) || number == typeof(double) || number == typeof(int));

    /// <summary>The vocabulary and the libraries over it that stand beside this test, read from the build's output, so a new one is
    /// read without being added here. The native track is left out: its insets are the platform's, in points.</summary>
    private static IEnumerable<Assembly> Libraries() =>
        Directory.EnumerateFiles(AppContext.BaseDirectory, "eQuantic.UI.*.dll").Select(Path.GetFileNameWithoutExtension).OfType<string>()
            .Where(name => !name.EndsWith(".Tests", StringComparison.Ordinal) && !name.StartsWith("eQuantic.UI.Native", StringComparison.Ordinal))
            .Select(Assembly.Load)
            .Where(library => library == typeof(Space).Assembly || library.GetReferencedAssemblies().Any(read => read.Name == typeof(Space).Assembly.GetName().Name));
}
