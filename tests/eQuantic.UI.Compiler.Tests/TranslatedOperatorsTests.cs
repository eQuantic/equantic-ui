using System.Reflection;
using eQuantic.UI.Compiler.CodeGen;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// An operator or a conversion of a compiled type is one the browser answers as .NET does, or it fails the build (#3257). It was
/// written as JavaScript's own and said nothing, so a <c>Half</c> was never rounded and two vectors were added into a text. What
/// each one on the list answers is <c>TranslatedOperatorsConformanceTests</c>', on both sides.
/// </summary>
public class TranslatedOperatorsTests
{
    private static readonly Dictionary<string, string> Tokens = new()
    {
        ["op_Addition"] = "+", ["op_Subtraction"] = "-", ["op_Multiply"] = "*", ["op_Division"] = "/", ["op_Modulus"] = "%",
        ["op_BitwiseAnd"] = "&", ["op_BitwiseOr"] = "|", ["op_ExclusiveOr"] = "^", ["op_LeftShift"] = "<<", ["op_RightShift"] = ">>",
        ["op_UnsignedRightShift"] = ">>>", ["op_Equality"] = "==", ["op_Inequality"] = "!=", ["op_LessThan"] = "<",
        ["op_GreaterThan"] = ">", ["op_LessThanOrEqual"] = "<=", ["op_GreaterThanOrEqual"] = ">=",
        ["op_UnaryNegation"] = "-", ["op_UnaryPlus"] = "+", ["op_LogicalNot"] = "!", ["op_OnesComplement"] = "~",
        ["op_Increment"] = "++", ["op_Decrement"] = "--",
    };

    private static readonly Lazy<IReadOnlyList<string>> Framework = new(() =>
    {
        var home = Path.GetDirectoryName(typeof(object).Assembly.Location);
        return [.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(path => Path.GetDirectoryName(path) == home)];
    });

    /// <summary>
    /// Every operator and conversion of the base library, applied: each is on the list, which the conformance suite runs, or fails
    /// the build. One the next .NET brings is refused until someone translates it, and one written as JavaScript's own fails here.
    /// </summary>
    [Fact]
    public void EveryOperatorOfTheBaseLibrary_IsOnTheList_OrFailsTheBuild()
    {
        var walked = OperatorsOfTheBaseLibrary().Select((method, index) => (Method: method, Member: Application(method, index), Name: "F" + index)).ToList();
        var applied = Applied([.. walked.Select(one => one.Member).OfType<string>()]);

        applied.Should().HaveCountGreaterThan(900, "the walk reads the base library");
        var bound = applied.Select(one => one.Name).ToHashSet();
        // Joined, so a failure names every one of them, where BeEmpty over a sequence names the first.
        string.Join("\n", walked.Where(one => !bound.Contains(one.Name) && NotWalked(one.Method) is null).Select(one => $"{one.Method.DeclaringType}: {one.Method}"))
            .Should().BeEmpty("an operator the walk leaves out is left out for a reason");
        string.Join("\n", applied.Where(one => one.Refused == TranslatedOperators.Signatures.Contains(one.Id))
                .Select(one => $"{one.Id}: {(one.Refused ? "refused, and on the list" : "written, and not on the list, as " + one.JavaScript)}"))
            .Should().BeEmpty();
    }

    /// <summary>A signature names an operator that is there, so one misspelt, or gone from .NET, is no silent hole in the list.</summary>
    [Fact]
    public void EverySignature_NamesAnOperator()
    {
        var compilation = Compilation("");

        TranslatedOperators.Signatures.Where(id => DocumentationCommentId.GetFirstSymbolForDeclarationId(id, compilation) is not IMethodSymbol
            { MethodKind: MethodKind.UserDefinedOperator or MethodKind.Conversion }).Should().BeEmpty();
    }

    /// <summary>A comparison with a null asks whether there is a value, which JavaScript answers for every type, though C# binds it to
    /// the type's own operator.</summary>
    [Theory]
    [InlineData("static bool Is(Uri? a) => a == null;")]
    [InlineData("static bool Is(Uri? a) => null != a;")]
    [InlineData("static bool Is(Version? a) => a != null;")]
    [InlineData("static bool Is(Version? a) => a == (Version?)null;")]
    [InlineData("static bool Is(Version? a) => a == default;")]
    [InlineData("static bool Is(System.Text.Json.Nodes.JsonNode? a) => a == null;")]
    [InlineData("static bool Is(Half? a) => a == null;")]
    [InlineData("static bool Is(System.Numerics.BigInteger? a) => a != null;")]
    [InlineData("static bool Is<T>(T? a) where T : Uri => a == null;")]
    [InlineData("static bool Is<T>(T? a) where T : class, System.Numerics.IEqualityOperators<T, T, bool> => a == null;")]
    [InlineData("static bool Is<T>(T? a) where T : struct, System.Numerics.INumber<T> => a == null;")]
    [InlineData("static bool Is((Uri?, int) a) => a == (null, 1);")]
    [InlineData("static bool Is((Uri?, int?) a) => (null, null) == a;")]
    [InlineData("static bool Is((Half?, (Uri?, int?)) a) => a != (null, (null, 1));")]
    [InlineData("static bool Is((Func<int>?, int) a, (Func<int>?, int) b) => a == b;")]
    [InlineData("static bool Is(Func<int>? a, Func<int>? b) => a == b || a == null || (Delegate?)b != null;")]
    // C# compares these by reference.
    [InlineData("static bool Is(MulticastDelegate a, MulticastDelegate b) => a == b;")]
    [InlineData("static bool Is((MulticastDelegate, int) a, (MulticastDelegate, int) b) => a == b;")]
    [InlineData("static bool Is(Func<int> a, Delegate b) => b != a;")]
    [InlineData("static bool Is((Func<int>, int) a, (Delegate, int) b) => a == b;")]
    [InlineData("static bool Is((Uri?, int) a) => a == ((Uri?)null, 1);")]
    [InlineData("static bool Is((int, (Half?, Uri?)) a) => a != (1, (null, default(Uri)));")]
    public void AComparisonWithANull_Stays(string member) => Refusals(member).Should().BeEmpty();

    /// <summary>Each place that applies an operator asks, the ones no operator token is written at among them.</summary>
    [Theory]
    [InlineData("static Half Go(Half a, Half b) => a + b;", "op_Addition")]
    [InlineData("static Half Go(Half a) => -a;", "op_UnaryNegation")]
    [InlineData("static Half Go(Half a) { a++; return a; }", "op_Increment")]
    [InlineData("static Half Go(Half a) => --a;", "op_Decrement")]
    [InlineData("static Half Go(Half a, Half b) { a *= b; return a; }", "op_Multiply")]
    [InlineData("static Half? Go(Half? a, Half? b) => a - b;", "op_Subtraction")]
    [InlineData("static float Go(Half a) => (float)a;", "op_Explicit")]
    [InlineData("static float? Go(Half? a) => (float?)a;", "op_Explicit")]
    [InlineData("static Half Go(byte a) => a;", "op_Implicit")]
    [InlineData("static float Go(List<Half> all) { var sum = 0f; foreach (float one in all) sum += one; return sum; }", "op_Explicit")]
    [InlineData("static bool Go((Half, int) a, (Half, int) b) => a == b;", "op_Equality")]
    [InlineData("static bool Go((Version, int) a, (Version, int) b) => a != b;", "op_Inequality")]
    [InlineData("static bool Go((Half, string?) a, Half h) => a == (h, null);", "op_Equality")]
    [InlineData("static bool Go((Half, int?) a, Half h) => a == (h, null);", "op_Equality")]
    [InlineData("static bool Go((int, (Half, int?)) a, Half h) => (1, (h, null)) == a;", "op_Equality")]
    // .NET answers no for two of different delegate types, which no function in the browser says it is.
    [InlineData("static bool Go((Delegate, int) a, (Delegate, int) b) => a == b;", "op_Equality")]
    [InlineData("static bool Go(Delegate a, Delegate b) => a != b;", "op_Inequality")]
    [InlineData("static bool Go(MulticastDelegate a, Delegate b) => a != b;", "op_Inequality")]
    [InlineData("static bool Go<T>((T, int) a, (T, int) b) where T : System.Numerics.INumber<T> => a == b;", "op_Equality")]
    [InlineData("static bool Go<T>((T, int) a, (T, int) b) where T : Uri => a != b;", "op_Inequality")]
    [InlineData("static bool Go((Address, int) a, (Address, int) b) => a == b;", "op_Equality")]
    [InlineData("static Int128 Go(Int128? a, long b) => a ?? b;", "op_Implicit")]
    [InlineData("static Int128[] Go(long b) => [b];", "op_Implicit")]
    [InlineData("static bool Go(System.Numerics.Vector2 a, System.Numerics.Vector2 b) => a == b;", "op_Equality")]
    [InlineData("static T Go<T>(T a, T b) where T : System.Numerics.INumber<T> => a + b;", "op_Addition")]
    [InlineData("static bool Go<T>(T a, T b) where T : System.Numerics.INumber<T> => a < b;", "op_LessThan")]
    public void AnOperatorNothingTranslates_FailsTheBuild_WhereverItIsApplied(string member, string @operator)
    {
        var refusals = Refusals(member);

        // C# names them as they are written: `Half.operator +(Half, Half)`, `Half.explicit operator float(Half)`.
        refusals.Should().ContainSingle().Which.Should().Contain(@operator switch
        {
            "op_Implicit" => "implicit operator",
            "op_Explicit" => "explicit operator",
            _ => $"operator {Tokens[@operator]}(",
        });
    }

    /// <summary>The refusal says what to write, and what it says builds: each remedy's own code, beside the operator it stands for.</summary>
    [Theory]
    [InlineData("static Half Go(Half a, Half b) => a + b;", "as a float", "static float Go(float a, float b) => a + b;")]
    [InlineData("static Int128 Go(Int128 a, Int128 b) => a / b;", "as a long or a decimal", "static long Go(long a, long b) => a / b;")]
    [InlineData("static System.Numerics.BigInteger Go(System.Numerics.BigInteger a) => -a;", "as a long or a decimal", "static decimal Go(decimal a) => -a;")]
    [InlineData("static bool Go(System.Text.Rune a, System.Text.Rune b) => a == b;", "as a string", "static bool Go(string a, string b) => a == b;")]
    [InlineData("static bool Go(Uri a, Uri b) => a == b;", "the address as a string", "static bool Go(string a, string b) => a == b;")]
    [InlineData("static long Go(System.Text.Json.Nodes.JsonNode a) => (long)a;", "a record of the app's own", "static long Go(Reading a) => a.Id;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonNode b) => a == b;", "'(int?)a == (int?)b'", "static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonNode b) => (int?)a == (int?)b;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonValue b) => a != b;", "whether they are one node", "static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonValue b) => (string?)a != (string?)b;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, object b) => a == b;", "whether they are one node", "static bool Go(System.Text.Json.Nodes.JsonNode a, object b) => a != null && b != null;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonNode b) => a.Equals(b);", "whether they are one node", "static bool Go(System.Text.Json.Nodes.JsonArray a, System.Text.Json.Nodes.JsonArray b) => a == b;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonNode b) => object.Equals(a, b);", "whether they are one node", "static bool Go(System.Text.Json.Nodes.JsonObject a, System.Text.Json.Nodes.JsonNode b) => a == b;")]
    [InlineData("static bool Go(System.Text.Json.Nodes.JsonNode a, System.Text.Json.Nodes.JsonNode b) => ReferenceEquals(a, b);", "whether they are one node", "static bool Go(System.Text.Json.Nodes.JsonNode a) => ReferenceEquals(a, null);")]
    [InlineData("static int Go(System.Text.Json.Nodes.JsonObject a) { IDictionary<string, System.Text.Json.Nodes.JsonNode?> all = a; return all.Count; }", "as the JsonObject it is", "static int Go(System.Text.Json.Nodes.JsonObject a) => a.Count;")]
    [InlineData("static bool Go(Delegate a, Delegate b) => a == b;", "a key of the app's own", "static bool Go(int a, int b) => a == b;")]
    [InlineData("static Memory<int> Go(int[] a) => a;", "Hold the array", "static ArraySegment<int> Go(int[] a) => a;")]
    [InlineData("static Cents Go(Cents a) => a++;", "'a = a + 1'", "static Cents Go(Cents a) { a = a + 1; return a; }")]
    [InlineData("static Cents? Go(Cents? a) { a <<= 2; return a; }", "'a = a << 2'", "static Cents? Go(Cents? a) { a = a << 2; return a; }")]
    [InlineData("static Label Go(Label a) { a += \"x\"; return a; }", "'a = a + \"x\"'", "static Label Go(Label a) { a = a + \"x\"; return a; }")]
    [InlineData("static Cents? Go(Cents? a, int n) { a *= n + 1; return a; }", "'a = a * (n + 1)'", "static Cents? Go(Cents? a, int n) { a = a * (n + 1); return a; }")]
    [InlineData("static Label Go(Label a, bool x) { a += x ? \"x\" : \"y\"; return a; }", "'a = a + (x ? \"x\" : \"y\")'", "static Label Go(Label a, bool x) { a = a + (x ? \"x\" : \"y\"); return a; }")]
    [InlineData("static Level Go(Level a) => a++;", "'a = (Level)(a + 1)'", "static Level Go(Level a) { a = (Level)(a + 1); return a; }")]
    [InlineData("static Cents Go(Purse a) => a.At().Kept++;", "kept in a variable first", "static Cents Go(Purse a) { var at = a.At(); at.Kept = at.Kept + 1; return at.Kept; }")]
    [InlineData("static bool Go(Version a, Version b) => a < b;", "a record or a struct of the app's own", "static bool Go(Release a, Release b) => a < b;")]
    [InlineData("static T Go<T>(T a, T b) where T : System.Numerics.INumber<T> => a + b;", "a Func the caller writes", "static T Go<T>(T a, T b, Func<T, T, T> add) => add(a, b);")]
    public void TheRefusal_SaysWhatToWrite(string member, string remedy, string instead)
    {
        Refusals(member).Should().ContainSingle().Which.Should().Contain(remedy);
        Refusals(instead).Should().BeEmpty("what a refusal offers builds");
    }

    /// <summary>A package's operator is no twin's either, unless the C# compiler wrote it for a record, whose value the browser
    /// compares.</summary>
    [Fact]
    public void APackagesOperator_FailsTheBuild_AndItsRecordsEqualityDoesNot()
    {
        var library = CSharpCompilation.Create("Acme.Money", [CSharpSyntaxTree.ParseText("""
            namespace Acme;
            public readonly struct Money { public Money(int n) { N = n; } public int N { get; } public static Money operator +(Money a, Money b) => new(a.N + b.N); public static implicit operator int(Money a) => a.N; }
            public readonly struct Points { public Points(int n) { N = n; } public int N { get; } public static implicit operator int(Points a) => a.N; public static implicit operator Points(int n) => new(n); }
            public readonly struct Words { public static bool operator ==(Words a, string? b) => b is null; public static bool operator !=(Words a, string? b) => b is not null; public override bool Equals(object? o) => false; public override int GetHashCode() => 0; }
            public sealed record Price(int N) { public static bool operator <(Price a, Price b) => a.N < b.N; public static bool operator >(Price a, Price b) => a.N > b.N; }
            """)], References(), new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        using var image = new MemoryStream();
        library.Emit(image).Success.Should().BeTrue("the library builds");
        var package = MetadataReference.CreateFromImage(image.ToArray());

        Refusals("static Acme.Money Go(Acme.Money a, Acme.Money b) => a + b;", package).Should().ContainSingle()
            .Which.Should().Contain("Acme.Money.operator +(").And.Contain("comes from 'Acme.Money'").And.Contain("[ServerAction]");
        Refusals("static int Go(Acme.Money a) => a;", package).Should().ContainSingle().Which.Should().Contain("implicit operator int");
        // Its conversions do the work of an operator it does not declare.
        Refusals("static Acme.Points Go(Acme.Points a) { a += 5; return a; }", package).Should().Contain(refusal => refusal.Contains("implicit operator int"));
        Refusals("static Acme.Points Go(Acme.Points a) { a++; return a; }", package).Should().ContainSingle();
        // A null it takes for a value is its own to answer.
        Refusals("static bool Go(Acme.Words a) => a == (string?)null;", package).Should().ContainSingle().Which.Should().Contain("Acme.Words.operator ==(");
        Refusals("static bool Go(Acme.Price a, Acme.Price b) => a < b;", package).Should().ContainSingle();
        Refusals("static bool Go(Acme.Price a, Acme.Price b) => a == b;", package).Should().BeEmpty();
        Refusals("static bool Go(Acme.Price a, Acme.Price b) => a != b;", package).Should().BeEmpty();
    }

    /// <summary>A page that holds a <c>Half</c> and shows it has the text .NET gives it, and applies no operator of it.</summary>
    [Fact]
    public void AHalfAPageHoldsAndPrints_IsNotRefused() =>
        Refusals("static string Go(Half a) => a.ToString() + $\"{a}\" + a;").Should().BeEmpty();

    /// <summary>Why no page can apply an operator by itself, or null for one the walk has to apply. An interface's are not here: they
    /// are abstract, and refused through the type parameter that reaches them, which has cases of its own.</summary>
    private static string? NotWalked(MethodInfo method)
    {
        var types = method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType).ToList();
        if (method.DeclaringType!.IsPrimitive || method.DeclaringType == typeof(decimal) || method.DeclaringType == typeof(string)) return "C#'s own";
        // An int is an int? by the language's own conversion, which names no method.
        if (Nullable.GetUnderlyingType(method.DeclaringType) is not null) return "C#'s own";
        // Closed over an int, a Vector<T>'s conversion to a Vector<int> is from a type to itself, which is C#'s identity.
        if (method.Name is "op_Implicit" or "op_Explicit" && types[0] == types[1]) return "C#'s own";
        // MulticastDelegate's own are named by no C#: the language compares two of them by reference.
        if (method.DeclaringType == typeof(MulticastDelegate)) return "no C#'s";
        if (method.Name == "op_False") return "asked with the operator beside it, by && alone";
        if (types.Any(type => type.IsPointer || type.IsByRef)) return "over a pointer";
        if (types.Any(type => type is { IsGenericType: true, IsNested: true })) return "over a type nested in a generic one";
        // Since C# 14 the language converts between an array, a text and a span itself.
        if (method.Name == "op_Implicit" && types.All(type => type.IsArray || type == typeof(string) || type.IsByRefLike)) return "C#'s own";
        return null;
    }

    private static IEnumerable<MethodInfo> OperatorsOfTheBaseLibrary()
    {
        foreach (var path in Framework.Value)
        {
            var assembly = Path.GetFileName(path) == "System.Private.CoreLib.dll" ? typeof(object).Assembly : Load(path);
            foreach (var declared in assembly is null ? [] : assembly.GetExportedTypes())
            {
                // An interface's are abstract, and a type parameter alone reaches them.
                if (declared.IsInterface) continue;
                // An instance one is what a compound assignment calls since C# 14.
                foreach (var method in Closed(declared).GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                    .Where(method => method.IsSpecialName && method.Name.StartsWith("op_", StringComparison.Ordinal)))
                    yield return method;
            }
        }

        // The trusted list holds a native library or two.
        static Assembly? Load(string path)
        {
            try { return Assembly.LoadFrom(path); }
            catch (BadImageFormatException) { return null; }
        }

        // One an int cannot close stays open, and an operator of it is named as one the walk leaves out.
        static Type Closed(Type declared)
        {
            if (!declared.IsGenericTypeDefinition) return declared;
            try { return declared.MakeGenericType([.. declared.GetGenericArguments().Select(_ => typeof(int))]); }
            catch (ArgumentException) { return declared; }
        }
    }

    /// <summary>The operator applied to parameters of its types, or null for one C# has no way to write: over a pointer or a type
    /// nested in a generic one, or one of a language that names others (<c>op_Exponent</c>).</summary>
    private static string? Application(MethodInfo method, int index)
    {
        var operands = method.GetParameters().Select(parameter => Named(parameter.ParameterType)).ToArray();
        if (Named(method.ReturnType) is not { } returned || operands.Contains(null)) return null;
        var isChecked = method.Name.StartsWith("op_Checked", StringComparison.Ordinal);
        var name = isChecked ? "op_" + method.Name["op_Checked".Length..] : method.Name;
        if (name == "op_True") return $"static int F{index}({operands[0]} a) => a ? 1 : 2;";
        if (name is "op_Implicit" or "op_Explicit") return $"static {returned} F{index}({operands[0]} a) => {In($"({returned})a")};";
        if (!Tokens.TryGetValue(name, out var token)) return null;
        // checked(a++) is no statement of C#'s, so the block is the checked one.
        return name is "op_Increment" or "op_Decrement" ? $"static {returned} F{index}({operands[0]} a) {{ {(isChecked ? "checked" : "")} {{ a{token}; }} return a; }}"
            : operands.Length == 1 ? $"static {returned} F{index}({operands[0]} a) => {In(token + "a")};"
            : $"static {returned} F{index}({operands[0]} a, {operands[1]} b) => {In($"a {token} b")};";

        string In(string applied) => isChecked ? $"checked({applied})" : applied;
    }

    private static string? Named(Type type)
    {
        if (type.IsByRef || type.IsPointer || type.IsGenericParameter || type == typeof(void)) return null;
        if (type.IsArray) return Named(type.GetElementType()!) is { } element ? element + "[]" : null;
        if (!type.IsGenericType) return "global::" + type.FullName!.Replace('+', '.');
        var arguments = type.GetGenericArguments().Select(Named).ToArray();
        if (type.IsNested || arguments.Contains(null)) return null;
        var full = type.GetGenericTypeDefinition().FullName!;
        return $"global::{full[..full.IndexOf('`')]}<{string.Join(", ", arguments)}>";
    }

    /// <summary>Each member's operator, by the signature C#'s documentation gives it, with what eqc made of it. One C# itself applies
    /// (a number's, a text's) binds to none, and one that does not compile is no operator a page could write.</summary>
    private static List<(string Name, string Id, bool Refused, string JavaScript)> Applied(IReadOnlyList<string> members)
    {
        var compilation = Compilation(string.Join("\n", members));
        var tree = compilation.SyntaxTrees.Single();
        var model = compilation.GetSemanticModel(tree);
        // An experimental API is an error until the project says it means to use it, which a page's may.
        var broken = compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error && !diagnostic.Id.StartsWith("SYSLIB", StringComparison.Ordinal))
            .Select(diagnostic => diagnostic.Location.GetLineSpan().StartLinePosition.Line).ToHashSet();
        var applied = new List<(string, string, bool, string)>();
        foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (broken.Contains(method.GetLocation().GetLineSpan().StartLinePosition.Line)) continue;
            var operators = model.GetOperation(method)!.Descendants().Select(OperatorOf).OfType<IMethodSymbol>().ToList();
            if (operators is not [var bound]) continue;
            var (diagnostics, javaScript) = Converted(method, model);
            applied.Add((method.Identifier.Text, bound.OriginalDefinition.GetDocumentationCommentId()!, diagnostics.Count > 0, javaScript));
        }
        return applied;
    }

    private static IMethodSymbol? OperatorOf(IOperation operation) => operation switch
    {
        // The == of two Delegates is C#'s own, which names no method, and calls the one the type declares.
        IBinaryOperation { OperatorMethod: null, LeftOperand.Type: { SpecialType: SpecialType.System_Delegate } declaring } binary =>
            declaring.GetMembers(binary.OperatorKind == BinaryOperatorKind.Equals ? "op_Equality" : "op_Inequality").OfType<IMethodSymbol>().FirstOrDefault(),
        IBinaryOperation binary => binary.OperatorMethod,
        IUnaryOperation unary => unary.OperatorMethod,
        IConversionOperation conversion => conversion.OperatorMethod,
        IIncrementOrDecrementOperation step => step.OperatorMethod,
        _ => null,
    };

    private static IReadOnlyList<string> Refusals(string member, params MetadataReference[] references)
    {
        var compilation = Compilation(member, references);
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).Should().BeEmpty("the C# compiles");
        var tree = compilation.SyntaxTrees.Single();
        var method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().First(one => one.Parent is ClassDeclarationSyntax { Identifier.Text: "Probes" });
        return [.. Converted(method, compilation.GetSemanticModel(tree)).Errors.Select(diagnostic => diagnostic.Message)];
    }

    private static (IReadOnlyList<ConversionDiagnostic> Errors, string JavaScript) Converted(MethodDeclarationSyntax method, SemanticModel model)
    {
        var converter = new CSharpToJsConverter { SymbolsAreAuthoritative = true };
        converter.SetSemanticModel(model);
        var javaScript = method.ExpressionBody is { } body ? converter.ConvertExpression(body.Expression) : converter.ConvertBlock(method.Body!);
        return ([.. converter.Diagnostics.Where(diagnostic => diagnostic.Severity == ConversionSeverity.Error)], javaScript);
    }

    private static IEnumerable<MetadataReference> References() => Framework.Value.Select(path => (MetadataReference)TestReferences.Of(path));

    private static CSharpCompilation Compilation(string members, params MetadataReference[] references) => CSharpCompilation.Create("Probes",
        [CSharpSyntaxTree.ParseText($$"""
            using System; using System.Collections.Generic;
            public readonly record struct Release(int Major) { public static bool operator <(Release a, Release b) => a.Major < b.Major; public static bool operator >(Release a, Release b) => a.Major > b.Major; }
            public sealed record Reading(long Id);
            public readonly record struct Cents(int Amount) { public static implicit operator int(Cents c) => c.Amount; public static implicit operator Cents(int v) => new(v); }
            public readonly record struct Label(string Text) { public static implicit operator string(Label l) => l.Text; public static implicit operator Label(string t) => new(t); }
            public readonly record struct Level(byte Value) { public static implicit operator byte(Level l) => l.Value; public static implicit operator Level(byte v) => new(v); }
            public sealed class Purse { public Cents Kept { get; set; } public Purse At() => this; }
            public sealed class Address(string text) : Uri(text);
            public static unsafe class Probes
            {
            {{members}}
            }
            """, new CSharpParseOptions(LanguageVersion.Preview))],
        References().Concat(references),
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true, nullableContextOptions: NullableContextOptions.Enable));
}
