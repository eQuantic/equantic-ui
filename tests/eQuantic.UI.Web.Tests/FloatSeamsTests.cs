using System.Reflection;
using System.Text.RegularExpressions;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// WHERE C# SAYS FLOAT, THE RUNTIME HANDS C# A SINGLE (#146). eqc rounds a float where C# code
/// PRODUCES one, and a value the browser produces enters C# code through a seam the hand-written
/// runtime owns: a scroll offset handed to <c>ScrollView.OnScrolled</c>, a drag's travel, a
/// pointer's position in a <c>CanvasPointer</c>. A raw double there is a value .NET could not hold.
/// <para>
/// The seams are DERIVED, never listed: every vocabulary callback whose delegate takes a float or a value that
/// holds one, every vocabulary type with a float member that the runtime's lowering constructs itself, what an
/// interface the browser implements hands its subscriber, and what a model the runtime drives is told. Each
/// must name a test in <c>float-seams.spec.ts</c>, which proves the rounding against a raw double,
/// so a callback added tomorrow fails here until the browser's side of it is proven.
/// </para>
/// <para>
/// The last two were missing (#2862): the runtime writes what it hands there as an object of its own, so no
/// constructor in its sources named the type. A frame's delta, a motion sample and the pointer's place over the
/// code, the sheet and the table were doubles.
/// </para>
/// </summary>
public class FloatSeamsTests
{
    private static string RepoRoot([System.Runtime.CompilerServices.CallerFilePath] string sourcePath = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", ".."));

    private static string Runtime => Path.Combine(RepoRoot(), "src", "eQuantic.UI.Runtime", "src");

    private static readonly Assembly Vocabulary = typeof(VisualNode).Assembly;

    private static bool IsFloat(Type type) => (Nullable.GetUnderlyingType(type) ?? type) == typeof(float);

    /// <summary>A callback the runtime invokes: a delegate-typed property taking a float.</summary>
    private static IEnumerable<string> Callbacks() =>
        Vocabulary.GetExportedTypes().SelectMany(type => type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(property => typeof(Delegate).IsAssignableFrom(property.PropertyType)
                && property.PropertyType.GetMethod("Invoke")!.GetParameters().Any(p => IsFloat(p.ParameterType)))
            .Select(property => $"{type.Name}.{property.Name}"));

    private static bool HasFloatMember(Type type) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Any(p => IsFloat(p.PropertyType))
        || type.GetFields(BindingFlags.Public | BindingFlags.Instance).Any(f => IsFloat(f.FieldType))
        || type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Any(m => !m.IsSpecialName && IsFloat(m.ReturnType));

    /// <summary>A value the runtime BUILDS from what the browser measured: a vocabulary type it
    /// constructs in its lowering or its DOM controllers (<c>new X(</c>, or the <c>XCtor</c> it
    /// was handed), and that has a float member.</summary>
    private static IEnumerable<string> ConstructedTwins()
    {
        var sources = Directory.EnumerateFiles(Path.Combine(Runtime, "dom"), "*.ts")
            .Concat(Directory.EnumerateFiles(Path.Combine(Runtime, "shared", "lowering"), "*.ts"))
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal));
        var constructed = sources
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\bnew\s+([A-Z]\w*?)(?:Ctor)?\s*\(")
                .Select(match => match.Groups[1].Value))
            .ToHashSet(StringComparer.Ordinal);
        return Vocabulary.GetExportedTypes()
            .Where(type => constructed.Contains(type.Name) && HasFloatMember(type))
            .Select(type => type.Name);
    }

    /// <summary>The vocabulary's values with a float member of their own that <paramref name="type"/> hands over,
    /// itself or a value inside it: a reading hands the vectors it is made of.</summary>
    private static IEnumerable<Type> FloatValuesIn(Type type)
    {
        var (pending, seen) = (new Stack<Type>([type]), new HashSet<Type>());
        while (pending.TryPop(out var next))
        {
            next = Nullable.GetUnderlyingType(next) ?? next;
            if (next.Assembly != Vocabulary || !seen.Add(next) || !IsValue(next)) continue;
            var members = next.GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.PropertyType).ToList();
            if (members.Any(IsFloat)) yield return next;
            members.ForEach(pending.Push);
        }
    }

    /// <summary>A struct or a record: what a call hands over by its members, where a node or a service is itself.</summary>
    private static bool IsValue(Type type) => !type.IsEnum && (type.IsValueType || type.GetMethod("<Clone>$") is not null);

    private static IEnumerable<Type> Handed(Type callback) =>
        callback.GetMethod("Invoke")!.GetParameters().Select(p => p.ParameterType);

    /// <summary>A value a callback is handed, by its type: one test holds it for every callback that takes it.</summary>
    private static IEnumerable<string> HandedValues() =>
        Vocabulary.GetExportedTypes().SelectMany(type => type
            .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(property => typeof(Delegate).IsAssignableFrom(property.PropertyType))
            .SelectMany(property => Handed(property.PropertyType))
            .SelectMany(FloatValuesIn)
            .Select(value => value.Name));

    /// <summary>What an interface of the vocabulary hands whoever subscribes to it: a frame's tick, a motion
    /// sample.</summary>
    private static IEnumerable<string> Subscriptions() =>
        from contract in Interfaces()
        from method in contract.GetMethods()
        from parameter in method.GetParameters()
        where typeof(Delegate).IsAssignableFrom(parameter.ParameterType)
        where Handed(parameter.ParameterType).Any(value => IsFloat(value) || FloatValuesIn(value).Any())
        select $"{contract.Name}.{method.Name}";

    /// <summary>What the runtime tells a model: a method of an interface the shared C# implements, whose arguments
    /// carry a float and which the runtime's own sources call.</summary>
    private static IEnumerable<string> ToldModels()
    {
        var shared = new[] { typeof(Components.TableScroll), typeof(Code.CodeEditorController), typeof(Sheet.SheetController) }
            .Select(type => type.Assembly).Distinct().SelectMany(assembly => assembly.GetTypes()).ToList();
        var calls = string.Concat(HandWritten().Select(File.ReadAllText));
        return from contract in Interfaces()
            where shared.Any(type => type is { IsAbstract: false, IsInterface: false } && contract.IsAssignableFrom(type))
            from method in contract.GetMethods()
            where method.GetParameters().Any(p => IsFloat(p.ParameterType) || FloatValuesIn(p.ParameterType).Any())
            where Regex.IsMatch(calls, $@"\.{char.ToLowerInvariant(method.Name[0])}{method.Name[1..]}\(")
            select $"{contract.Name}.{method.Name}";
    }

    private static IEnumerable<Type> Interfaces() => Vocabulary.GetExportedTypes().Where(type => type is { IsInterface: true, IsGenericType: false });

    /// <summary>The runtime's own sources, without its specs and without the twins eqc writes.</summary>
    private static IEnumerable<string> HandWritten() =>
        Directory.EnumerateFiles(Runtime, "*.ts", SearchOption.AllDirectories)
            .Where(file => !file.EndsWith(".spec.ts", StringComparison.Ordinal)
                && Path.GetFileName(Path.GetDirectoryName(file)) != "components");

    [Fact]
    public void EveryFloatSeam_IsProvenToHandCSharpASingle()
    {
        var seams = Callbacks().Concat(ConstructedTwins()).Concat(HandedValues()).Concat(Subscriptions()).Concat(ToldModels())
            .Distinct().Order(StringComparer.Ordinal).ToList();
        seams.Should().Contain(
            ["ScrollView.OnScrolled", "CanvasPointer", "BoxConstraints", "IFrameTicker.OnFrame", "IMotionSensor.Subscribe",
                "ICodeSurfaceModel.HandlePointer", "ISheetSurfaceModel.HandlePointer", "ITableScrollModel.Pointer"],
            "the scan must reach the seams it exists for, or the check below holds on nothing");

        var spec = File.ReadAllText(Path.Combine(Runtime, "shared", "float-seams.spec.ts"));
        var proven = Regex.Matches(spec, @"\bit\('([^']+)'").Select(match => match.Groups[1].Value)
            .ToHashSet(StringComparer.Ordinal);

        seams.Where(seam => !proven.Contains(seam)).Should().BeEmpty(
            "each of these hands a value the browser measured to C# code that declares it a float — "
            + "round it where the runtime hands it over, and prove it with an `it('<seam>')` in "
            + "src/eQuantic.UI.Runtime/src/shared/float-seams.spec.ts");
        proven.Where(test => !seams.Contains(test)).Should().BeEmpty(
            "a test in float-seams.spec.ts names a seam the vocabulary no longer has");
    }
}
