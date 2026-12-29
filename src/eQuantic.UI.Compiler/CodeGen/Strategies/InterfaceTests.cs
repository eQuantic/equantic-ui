using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// A type test against an INTERFACE (<c>x is IFoo</c>, <c>x as IFoo</c>, a type pattern <c>IFoo f</c>), as .NET
/// answers it off the type: whether the value's class implements the interface. JavaScript has no interfaces,
/// so the twin of every class, struct and component this compiler writes declares the interfaces a test can ask
/// for in <c>static $interfaces</c> (<see cref="DeclaredBy"/>), those of its bases included, and the test reads
/// it (<see cref="Eq.TypesImplements"/>). The test was <c>x != null</c>, true for any value: the element engine's
/// <c>(state as IDisposable)?.Dispose()</c> called a <c>dispose</c> no state had, and threw (#1464).
/// <para>
/// A test the browser cannot answer is refused (EQ2015) rather than guessed: an interface with type arguments,
/// which JavaScript erases, so <c>IFoo&lt;int&gt;</c> could not be told from <c>IFoo&lt;string&gt;</c>; and an
/// interface that values the browser holds as its own (a string, a number, an array) or classes the runtime
/// writes by hand implement, since none of them could say so: every interface of the platform but
/// <c>IDisposable</c>, and the visual vocabulary's. An interface of the app's own, or of an assembly the runtime
/// carries transpiled whole, is implemented only by classes this compiler writes, and <c>IDisposable</c> only by
/// classes, so a test of either reads what the class declares.
/// </para>
/// </summary>
internal static class InterfaceTests
{
    /// <summary>
    /// The array a twin's <c>static $interfaces</c> holds: the name .NET gives each interface of
    /// <paramref name="type"/> a test can ask for, its bases' included, and its own and its bases' where another type tells
    /// a value by it (<see cref="TypesAskedByName"/>), or null when it has none. A collection says it is one too,
    /// <c>ICollection&lt;T&gt;</c> by its definition's name, whatever it holds: the runtime asks its <c>Count</c> where .NET does, and
    /// asked it of any class that had a <c>Size</c> (#3064). It says beside it what it is a collection of, where a sequence of a base
    /// may be one of it, a reference type no type parameter says: LINQ's <c>Contains</c> asks that one alone (#3315). A dictionary says
    /// so too, which the runtime asks by the members the class declares (#3288). And so does an <c>IComparable</c>, which .NET's default comparer asks
    /// each object it is handed for (#2991). No test can ask for either.
    /// </summary>
    public static JsExpr? DeclaredBy(INamedTypeSymbol type)
    {
        var names = type.AllInterfaces.Where(each => Testable(each) || IsComparable(each) || IsCollection(each) || each.IsDictionary()).Select(each => each.MetadataFullName())
            .Concat(type.AllInterfaces.Where(each => IsCollection(each) && each.TypeArguments is [{ IsReferenceType: true } held] && !held.MentionsTypeParameter())
                .Select(each => ReflectionName.Of(each)))
            .Concat(TypesAskedByName.DeclaredBy(type)).Distinct().OrderBy(name => name, StringComparer.Ordinal).ToList();
        return names.Count == 0 ? null : JsExpr.Array(names.Select(name => JsExpr.Literal(JsStringLiteral.Quote(name))).ToList());
    }

    /// <summary>
    /// The test that the value at <paramref name="access"/> implements <paramref name="contract"/>, or
    /// <c>false</c> once a test the browser cannot answer is refused (EQ2015) at <paramref name="at"/>.
    /// </summary>
    public static string Test(INamedTypeSymbol contract, string access, SyntaxNode at, ConversionContext context)
    {
        if (Refusal(contract) is { } reason)
        {
            context.Report(at, ConversionSeverity.Error, "EQ2015",
                $"A type test against the interface '{contract.ToDisplayString()}' has no JavaScript translation: {reason}. "
                + "Test for the class the value is, or for an interface of the app's own that the class implements.");
            return "false";
        }
        return TestOf(contract, access, context)!;
    }

    /// <summary>The same test, or null where the browser cannot answer it: for one the C# does not write.</summary>
    internal static string? TestOf(INamedTypeSymbol contract, string access, ConversionContext context)
    {
        return Testable(contract) ? Declares(access, ExceptionTypes.NameOf(contract), context) : null;
    }

    /// <summary>The test that the class of the value at <paramref name="access"/> declares <paramref name="name"/>.</summary>
    internal static string Declares(string access, string name, ConversionContext context)
    {
        context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.TypesImplements}({access}, {JsStringLiteral.Quote(name)})";
    }

    /// <summary>Whether <paramref name="contract"/> is <c>ICollection&lt;T&gt;</c> or <c>ICollection</c>, the two .NET counts a sequence by.</summary>
    private static bool IsCollection(INamedTypeSymbol contract) =>
        contract.OriginalDefinition.SpecialType == SpecialType.System_Collections_Generic_ICollection_T
        || contract is { Name: "ICollection", Arity: 0, ContainingType: null }
        && contract.ContainingNamespace is { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

    /// <summary>Whether a test against <paramref name="contract"/> reads what a class declares.</summary>
    private static bool Testable(INamedTypeSymbol contract) => Refusal(contract) is null;

    /// <summary>Why a test against <paramref name="contract"/> cannot be answered, or null when it can.</summary>
    private static string? Refusal(INamedTypeSymbol contract)
    {
        if (contract.Arity > 0 || contract.ContainingType is { IsGenericType: true })
            return "JavaScript erases its type arguments, so the test could not tell its constructions apart";
        if (IsDisposable(contract)) return null;
        if (contract.Locations.Any(location => location.IsInSource)) return null;
        if (contract.IsTranspiledRuntime()) return null;
        return contract.IsRuntimeProvided()
            ? "the runtime writes the classes that implement it by hand, and they declare no interface"
            : "values the browser holds as its own, a string, a number or an array, may implement it, and none of them could say so";
    }

    /// <summary>Whether <paramref name="contract"/> is <c>System.IDisposable</c>.</summary>
    private static bool IsDisposable(INamedTypeSymbol contract) => IsOfSystem(contract, nameof(IDisposable));

    /// <summary>Whether <paramref name="contract"/> is <c>System.IComparable</c>, the one with no type argument.</summary>
    private static bool IsComparable(INamedTypeSymbol contract) => IsOfSystem(contract, nameof(IComparable));

    private static bool IsOfSystem(INamedTypeSymbol contract, string name) =>
        contract is { Arity: 0, ContainingType: null } && contract.Name == name
        && contract.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };
}
