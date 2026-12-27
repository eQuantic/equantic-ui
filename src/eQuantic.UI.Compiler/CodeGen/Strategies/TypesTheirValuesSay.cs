using eQuantic.UI.Compiler.CodeGen.Ir;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// The types of .NET's the browser holds as an object of the runtime's that says which .NET type it is: every collection but
/// a list, a <c>StringBuilder</c>, and what cancels. A type test asks the value for that name (<see cref="Eq.TypesIs"/>), so
/// the module that asks imports none of their classes, and a page that rules a dictionary out downloads no dictionary. The
/// test was whether the value is there, so a string was a <c>StringBuilder</c> and the first arm of a <c>switch</c> took any
/// value (#3163).
/// <para>
/// No class of the app's derives from one: the browser has none to extend, and the build refuses it
/// (<see cref="TwinBase"/>). So the name is the whole answer. The type arguments are erased, as a list's are:
/// <c>o is Queue&lt;int&gt;</c> holds for a queue of strings. The runtime answers the name under <c>TYPE</c>
/// (<c>utils/protocols.ts</c>), and <c>EveryTypeTestIsAnsweredOrRefusedTests</c> holds the two to each other.
/// </para>
/// </summary>
internal static class TypesTheirValuesSay
{
    private static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "System.Collections.Generic.Dictionary`2",
        "System.Collections.Generic.SortedDictionary`2",
        "System.Collections.Generic.SortedList`2",
        "System.Collections.Generic.HashSet`1",
        "System.Collections.Generic.SortedSet`1",
        "System.Collections.Generic.Queue`1",
        "System.Collections.Generic.Stack`1",
        "System.Collections.Generic.LinkedList`1",
        "System.Collections.Generic.LinkedListNode`1",
        "System.Text.StringBuilder",
        "System.Threading.CancellationToken",
        "System.Threading.CancellationTokenSource",
        "System.Threading.CancellationTokenRegistration",
    };

    /// <summary>Every name a value of the runtime's says for itself, as a type test asks it.</summary>
    public static IReadOnlyCollection<string> All => Names;

    /// <summary>The test that <paramref name="access"/> says it is a <paramref name="type"/>, or null for a type no value
    /// says it is.</summary>
    public static string? Test(INamedTypeSymbol type, string access, ConversionContext context)
    {
        if (!BoundaryShape.IsPlatform(type)) return null;
        var name = ExceptionTypes.DefinedName(type);
        if (!Names.Contains(name)) return null;
        context.UsedHelpers.Add(Eq.Import);
        return $"{Eq.TypesIs}({access}, {JsStringLiteral.Quote(name)})";
    }
}
