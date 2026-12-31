using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What a call of a component's constructor hands for each parameter, for one that takes a service: the one layout a
/// construction site and a base's call are both written by (#2868, #3041).
/// <para>
/// A service stands where the C# constructor declares it, and what the call hands for it is what the component holds, as
/// .NET has it: an object, one the container gave, or <c>null</c>, written or left to the parameter's default.
/// <c>undefined</c> alone has the twin's constructor ask the container, and nothing C# hands is undefined: the router builds
/// a page with it, and so does the factory the SDK writes, whose own asking (<c>CapabilityScope.Require</c>) is its host's.
/// The argument was dropped whatever it was, and the twin asked the container instead: a service of the caller's own was
/// gone in the browser, and a component handed <c>null</c> drew with the registered one.
/// </para>
/// </summary>
internal sealed class ServicePlaces
{
    private readonly IMethodSymbol _called;

    private ServicePlaces(IMethodSymbol called) => _called = called;

    /// <summary>The layout of a call of <paramref name="called"/>, or null where it is no component's or takes no service: there
    /// the arguments go as any call's do.</summary>
    public static ServicePlaces? Of(IMethodSymbol called) =>
        called.ContainingType.IsUiComponent() && called.Parameters.Any(CapabilityRule.IsDependency) ? new(called) : null;

    /// <summary>
    /// How many arguments the call passes, of those <paramref name="written"/> holds for each parameter: up to the last one it
    /// writes, and up to the last one C# hands something of its own for, the <c>null</c> of a service left out, which is not the
    /// container's, and the empty array of a params parameter given nothing.
    /// </summary>
    public int PassedCount<T>(IReadOnlyList<T?> written) where T : class
    {
        var last = _called.Parameters.Length - 1;
        while (last >= 0 && written[last] is null && !IsService(last) && !BoundArguments.TakesAnArray(_called.Parameters[last])) last--;
        return last + 1;
    }

    /// <summary>What goes to a parameter the call writes nothing for: its default, as <paramref name="defaultOf"/> writes one,
    /// <c>null</c> for a service, and no element for a params parameter.</summary>
    public JsExpr Missing(int place, Func<IParameterSymbol, JsExpr> defaultOf) =>
        IsService(place) ? JsExpr.Literal("null")
        : BoundArguments.TakesAnArray(_called.Parameters[place]) ? JsExpr.Array([])
        : defaultOf(_called.Parameters[place]);

    /// <summary>What a base's call passes: each argument of <paramref name="written"/> as <paramref name="read"/> gives it, a
    /// params parameter's elements as the array it is.</summary>
    public List<JsExpr> Passed(IReadOnlyList<IReadOnlyList<BoundArguments.Slot>?> written, Func<int, JsExpr> read) =>
        Enumerable.Range(0, PassedCount(written)).Select(place => written[place] switch
        {
            // The twin's own default is what it leaves out: its signature has it.
            null => Missing(place, _ => JsExpr.Identifier("undefined")),
            [{ Spread: true } whole] => read(whole.Written),
            var elements when BoundArguments.TakesAnArray(_called.Parameters[place]) =>
                JsExpr.Array(elements.Select(element => read(element.Written)).ToList()),
            var single => read(single[0].Written),
        }).ToList();

    private bool IsService(int place) => CapabilityRule.IsDependency(_called.Parameters[place]);

    /// <summary>
    /// What <paramref name="argument"/> hands for <paramref name="parameter"/>, as <paramref name="convert"/> writes it: a value
    /// as it is, and a service as C# holds it, <c>null</c> where the browser reads one it was never given as undefined. The
    /// factory's own asking is not converted: it is not written.
    /// </summary>
    public JsExpr Handed(IOperation? argument, IParameterSymbol parameter, Func<JsExpr> convert)
    {
        if (!IsService(parameter.Ordinal)) return convert();
        if (AsksTheScope(argument, parameter)) return JsExpr.Identifier("undefined");
        var value = convert();
        // `null!` is null: the `!` is the compiler's alone, in TypeScript as in C#.
        while (value is JsUnary { Operator: "!", IsPrefix: false } trusted) value = trusted.Operand;
        return value is JsNew or JsLiteral or JsIdentifier { Name: "this" } ? value
            : JsExpr.Binary(value, "??", JsExpr.Literal("null"));
    }

    /// <summary>Whether <paramref name="argument"/> is the call the generated factory writes for the service
    /// <paramref name="parameter"/> takes, <c>CapabilityScope.Require</c> for one the component cannot work without and
    /// <c>Resolve</c> for any other (<c>AppFactorySurfaceGenerator</c>), which is what the twin asks for itself.</summary>
    private static bool AsksTheScope(IOperation? argument, IParameterSymbol parameter)
    {
        while (argument is IConversionOperation converted) argument = converted.Operand;
        return argument is IInvocationOperation { TargetMethod: { TypeArguments: [var asked] } method }
            && method.Name == (CapabilityRule.IsRequired(parameter) ? "Require" : "Resolve")
            && method.ContainingType.ToDisplayString() == "eQuantic.UI.Primitives.CapabilityScope"
            && SymbolEqualityComparer.Default.Equals(asked, parameter.Type);
    }
}
