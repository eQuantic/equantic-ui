using System.Text.RegularExpressions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// Every user-defined conversion a VOCABULARY type declares crosses into the twin as a call — eqc calls
/// the static the runtime's twin carries, <c>IconGlyph.fromIcons('search')</c> — and one whose hand-written
/// twins take the operand as it is says why, with <c>[ConversionPassesThrough]</c> (#281). Neither half may
/// be implicit: a crossing conversion whose static the twin lacks is a call to nothing, and a pass-through
/// without a reason is the silent default this replaced. A pass-through crosses too, wherever its value
/// lands in code eqc writes rather than in a hand-written twin (#2425), so its static is held as well.
/// <para>
/// The set is DERIVED, never listed: every conversion operator on every type in a namespace the
/// runtime provides, read by Roslyn from the assemblies this test loads, named by the compiler's
/// own rule (<see cref="UserDefinedOperators.ConversionName"/>). The runtime's <c>tsc</c> already
/// fails on a conversion a shared component USES; this one covers the conversion nothing uses yet.
/// </para>
/// </summary>
public class VocabularyConversionTests
{
    [Fact]
    public void EveryVocabularyConversion_CrossesToAStaticOfItsTwin_AndAPassThroughSaysWhy()
    {
        var conversions = VocabularyConversions().ToList();
        conversions.Should().Contain(c => c.Type.Name == "IconGlyph",
            "the scan must reach the vocabulary at all, or every check below passes on nothing");

        var twins = RuntimeTwinSources();
        var failures = new List<string>();
        foreach (var (type, conversion) in conversions)
        {
            if (UserDefinedOperators.PassesThrough(conversion))
            {
                var reason = conversion.GetAttributes()
                    .FirstOrDefault(a => a.AttributeClass?.Name == "ConversionPassesThroughAttribute")
                    ?.ConstructorArguments.FirstOrDefault().Value as string;
                if (string.IsNullOrWhiteSpace(reason))
                    failures.Add($"{type.Name}: {conversion} passes through without saying why");
            }
            var name = UserDefinedOperators.ConversionName(conversion);
            if (!TwinDeclaresStatic(twins, type.Name, name))
                failures.Add($"{type.Name}: {conversion} crosses as `{type.Name}.{name}(…)`, and no twin of {type.Name} declares `static {name}(`");
        }

        failures.Should().BeEmpty();
    }

    /// <summary>
    /// The same for the OPERATORS a vocabulary type declares (#2448): eqc calls the static its twin carries
    /// (<c>Space.opMultiply</c>), as it does for a conversion, where JavaScript's own <c>*</c> on an object is NaN and builds.
    /// One a type does not mean for the client is <c>[ServerOnly]</c> (<c>Point</c>'s), itself or with its whole type
    /// (<c>Matrix2D</c>), which the fence refuses instead.
    /// </summary>
    [Fact]
    public void EveryVocabularyOperator_IsCalledAsAStaticOfItsTwin_OrIsFencedFromTheClient()
    {
        var operators = VocabularyOperators().ToList();
        operators.Should().Contain(o => o.Type.Name == "Space", "the scan must reach the vocabulary at all, or every check below passes on nothing");

        var twins = RuntimeTwinSources();
        var failures = new List<string>();
        foreach (var (type, method) in operators)
        {
            var fenced = method.GetAttributes().Concat(type.GetAttributes()).Any(a => a.AttributeClass?.Name == "ServerOnlyAttribute");
            if (fenced) continue;
            var name = method.Name switch
            {
                "op_Addition" => "opAdd", "op_Subtraction" => "opSubtract", "op_Multiply" => "opMultiply",
                "op_Division" => "opDivide", "op_Modulus" => "opModulo", "op_UnaryNegation" => "opNegate",
                "op_UnaryPlus" => "opPlus", "op_LessThan" => "opLessThan", "op_GreaterThan" => "opGreaterThan",
                "op_LessThanOrEqual" => "opLessOrEqual", "op_GreaterThanOrEqual" => "opGreaterOrEqual",
                _ => null,
            };
            if (name is null) failures.Add($"{type.Name}: {method} is an operator this test does not name a static for");
            else if (!TwinDeclaresStatic(twins, type.Name, name))
                failures.Add($"{type.Name}: {method} is called as `{type.Name}.{name}(…)`, and no twin of {type.Name} declares `static {name}(`; give it one or mark the operator [ServerOnly]");
        }

        failures.Should().BeEmpty();
    }

    private static IEnumerable<(INamedTypeSymbol Type, IMethodSymbol Operator)> VocabularyOperators() =>
        VocabularyTypes().SelectMany(type => type.GetMembers().OfType<IMethodSymbol>()
            .Where(m => m.MethodKind == MethodKind.UserDefinedOperator && !m.IsImplicitlyDeclared
                && m.Name is not ("op_Equality" or "op_Inequality"))
            .Select(m => (type, m)));

    /// <summary>Every conversion operator of every public type in a runtime-provided namespace, from
    /// the vocabulary assemblies in this test's output — the assemblies that reference Primitives.</summary>
    private static IEnumerable<(INamedTypeSymbol Type, IMethodSymbol Conversion)> VocabularyConversions() =>
        VocabularyTypes().SelectMany(type => type.GetMembers().OfType<IMethodSymbol>()
            .Where(m => m.MethodKind == MethodKind.Conversion).Select(m => (type, m)));

    /// <summary>Every public type of the vocabulary assemblies a runtime provides.</summary>
    private static IEnumerable<INamedTypeSymbol> VocabularyTypes()
    {
        var directory = AppContext.BaseDirectory;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.GetFiles(directory, "eQuantic.UI.*.dll"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .ToList();
        var compilation = CSharpCompilation.Create("VocabularyConversions", references: references);

        foreach (var assembly in compilation.References
                     .Select(compilation.GetAssemblyOrModuleSymbol)
                     .OfType<IAssemblySymbol>()
                     .Where(a => a.Name.StartsWith("eQuantic.UI.", StringComparison.Ordinal)))
        {
            foreach (var type in Types(assembly.GlobalNamespace))
            {
                if (type.DeclaredAccessibility != Accessibility.Public) continue;
                if (!type.IsRuntimeProvided()) continue;
                yield return type;
            }
        }
    }

    private static IEnumerable<INamedTypeSymbol> Types(INamespaceSymbol ns)
    {
        foreach (var type in ns.GetTypeMembers()) yield return type;
        foreach (var child in ns.GetNamespaceMembers())
            foreach (var type in Types(child)) yield return type;
    }

    /// <summary>The runtime's hand-written and transpiled TypeScript, specs excluded.</summary>
    private static List<string> RuntimeTwinSources()
    {
        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        var src = Path.Combine(root, "src", "eQuantic.UI.Runtime", "src");
        return Directory.GetFiles(src, "*.ts", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(".spec.ts", StringComparison.Ordinal))
            .Select(File.ReadAllText)
            .ToList();
    }

    /// <summary>Whether some twin's <c>class {type}</c> body declares <c>static {name}(</c> — the body
    /// running from the class to the next top-level declaration.</summary>
    private static bool TwinDeclaresStatic(IEnumerable<string> sources, string type, string name)
    {
        var head = new Regex($@"^export (?:abstract )?class {Regex.Escape(type)}\b", RegexOptions.Multiline);
        var next = new Regex(@"^(?:export |class |const |function )", RegexOptions.Multiline);
        foreach (var source in sources)
        {
            foreach (Match match in head.Matches(source))
            {
                var bodyStart = match.Index + match.Length;
                var end = next.Match(source, bodyStart);
                var body = source[bodyStart..(end.Success ? end.Index : source.Length)];
                if (body.Contains($"static {name}(", StringComparison.Ordinal)) return true;
            }
        }
        return false;
    }
}
