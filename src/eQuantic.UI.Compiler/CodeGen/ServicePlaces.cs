using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where the arguments of a component's constructor go in its twin's, for a component that takes a service: the one layout
/// a construction site and a base's call are both written by (#2868, #3041).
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
    /// <summary>Each parameter of the twin's constructor, in order, with the one of the constructor called that fills it, or
    /// null where that constructor has none, and whether C# leaves the component without it there.</summary>
    private readonly IReadOnlyList<(IParameterSymbol Twins, IParameterSymbol? Called, bool Unset)> _places;

    private ServicePlaces(IReadOnlyList<(IParameterSymbol, IParameterSymbol?, bool)> places) => _places = places;

    /// <summary>The layout of a call of <paramref name="called"/>, or null where it is no component's or neither it nor the
    /// twin's constructor takes a service: there the arguments go as any call's do.</summary>
    public static ServicePlaces? Of(IMethodSymbol called)
    {
        if (!called.ContainingType.IsUiComponent()) return null;
        var twins = TwinsConstructor(called.ContainingType) ?? called;
        if (!twins.Parameters.Concat(called.Parameters).Any(CapabilityRule.IsDependency)) return null;
        if (SymbolEqualityComparer.Default.Equals(twins, called))
            return new([.. twins.Parameters.Select(parameter => (parameter, (IParameterSymbol?)parameter, false))]);

        // The twin has one constructor, its widest, whichever C# calls (#2897). A narrower one's services go to the places of
        // the same type, by name where a type has more than one, and what else it takes fills the rest in order. One it does
        // not take is nobody's, null, where it chains to no other constructor, and the container's where it does, since what
        // it chains with is not read here.
        var values = new Queue<IParameterSymbol>(called.Parameters.Where(parameter => !CapabilityRule.IsDependency(parameter)));
        var chains = called.ReadDeclarations().FirstOrDefault()?.GetSyntax() is not { } declared
            || declared is ConstructorDeclarationSyntax { Initializer.ThisOrBaseKeyword.RawKind: (int)SyntaxKind.ThisKeyword };
        return new([.. twins.Parameters.Select(parameter => CapabilityRule.IsDependency(parameter)
            ? OfItsType(called, parameter) is { } own ? (parameter, own, false) : (parameter, null, !chains)
            : (parameter, values.TryDequeue(out var value) ? value : null, false))]);

        IParameterSymbol? OfItsType(IMethodSymbol constructor, IParameterSymbol place)
        {
            var own = constructor.Parameters.Where(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, place.Type)).ToList();
            return own.FirstOrDefault(parameter => parameter.Name == place.Name)
                ?? (own.Count == 1 && twins.Parameters.Count(parameter => SymbolEqualityComparer.Default.Equals(parameter.Type, place.Type)) == 1 ? own[0] : null);
        }
    }

    /// <summary>Whether the twin of <paramref name="component"/> takes anything before the config object its constructor ends
    /// with, so a constructor over it has to say what it hands, and cannot forward what it is given.</summary>
    public static bool TwinTakesArguments(INamedTypeSymbol component) =>
        component.IsUiComponent() && TwinsConstructor(component) is { Parameters.IsEmpty: false };

    /// <summary>The constructor a component's twin is written from: the widest it declares, a primary one before another as
    /// wide, and the first declared of two (<c>ComponentParser</c>, <c>TypeScriptEmitter</c>).</summary>
    private static IMethodSymbol? TwinsConstructor(INamedTypeSymbol component) => component.InstanceConstructors
        .Where(constructor => !constructor.IsImplicitlyDeclared)
        .OrderByDescending(constructor => constructor.Parameters.Length)
        .ThenByDescending(constructor => constructor.ReadDeclarations().FirstOrDefault()?.GetSyntax() is TypeDeclarationSyntax)
        .FirstOrDefault();

    /// <summary>How many places the twin's constructor has, its config aside.</summary>
    public int Count => _places.Count;

    /// <summary>The place <paramref name="parameter"/> of the constructor called fills, or -1 where the twin has none for it.</summary>
    public int PlaceOf(IParameterSymbol parameter)
    {
        for (var place = 0; place < _places.Count; place++)
            if (_places[place].Called is { } called && called.Ordinal == parameter.Ordinal) return place;
        return -1;
    }

    /// <summary>What the call hands at each place: what <paramref name="written"/> holds for the parameter that fills it.</summary>
    public T?[] Laid<T>(IReadOnlyList<T?> written) where T : class =>
        [.. _places.Select(place => place.Called is { } called ? written[called.Ordinal] : null)];

    /// <summary>
    /// How many places the call passes, of those <paramref name="laid"/> fills: up to the last argument it writes, and up to
    /// the last one C# hands something of its own for, the <c>null</c> of a service left out or never taken, which is not the
    /// container's, and the empty array of a params parameter given nothing.
    /// </summary>
    public int PassedCount<T>(IReadOnlyList<T?> laid) where T : class
    {
        var last = _places.Count - 1;
        while (last >= 0 && laid[last] is null && !_places[last].Unset
               && !(_places[last].Called is { } called && (IsService(last) || BoundArguments.TakesAnArray(called)))) last--;
        return last + 1;
    }

    /// <summary>What goes to a place the call writes nothing for: the default of the parameter that fills it, as
    /// <paramref name="defaultOf"/> writes one, <c>null</c> for a service, no element for a params parameter, and
    /// <c>undefined</c> where the constructor called has no such parameter and may have its value otherwise.</summary>
    public JsExpr Missing(int place, Func<IParameterSymbol, JsExpr> defaultOf) =>
        _places[place].Called is not { } called ? _places[place].Unset ? JsExpr.Literal("null") : JsExpr.Identifier("undefined")
        : IsService(place) ? JsExpr.Literal("null")
        : BoundArguments.TakesAnArray(called) ? JsExpr.Array([])
        : defaultOf(called);

    /// <summary>What a call the bound tree lists passes: each written argument of <paramref name="laid"/> as <paramref name="read"/>
    /// gives it, in its place, a params parameter's elements as the array it is, and for one left out before another what
    /// <paramref name="defaultOf"/> writes, or <c>undefined</c>, which has the twin take its own default.</summary>
    public List<JsExpr> Passed(IReadOnlyList<IReadOnlyList<BoundArguments.Slot>?> laid, Func<int, JsExpr> read,
        Func<IParameterSymbol, JsExpr>? defaultOf = null) =>
        Enumerable.Range(0, PassedCount(laid)).Select(place => laid[place] switch
        {
            null => Missing(place, defaultOf ?? (_ => JsExpr.Identifier("undefined"))),
            [{ Spread: true } whole] => read(whole.Written),
            var elements when _places[place].Called is { } called && BoundArguments.TakesAnArray(called) =>
                JsExpr.Array(elements.Select(element => read(element.Written)).ToList()),
            var single => read(single[0].Written),
        }).ToList();

    private bool IsService(int place) => CapabilityRule.IsDependency(_places[place].Twins);

    /// <summary>
    /// What <paramref name="argument"/> hands for <paramref name="parameter"/>, as <paramref name="convert"/> writes it: a value
    /// as it is, and a service as C# holds it, <c>null</c> where the browser reads one it was never given as undefined. The
    /// factory's own asking, and an argument the twin has no place for, are not converted: neither is written.
    /// </summary>
    public JsExpr Handed(IOperation? argument, IParameterSymbol parameter, Func<JsExpr> convert)
    {
        var place = PlaceOf(parameter);
        if (place < 0) return JsExpr.Identifier("undefined");
        if (!IsService(place)) return convert();
        if (AsksTheScope(argument, parameter)) return JsExpr.Identifier("undefined");
        var value = convert();
        // `null!` is null: the `!` is the compiler's alone, in TypeScript as in C#.
        while (value is JsUnary { Operator: "!", IsPrefix: false } trusted) value = trusted.Operand;
        return value is JsNew or JsLiteral or JsIdentifier { Name: "this" } ? value
            : JsExpr.Binary(value, "??", JsExpr.Literal("null"));
    }

    /// <summary>The same of an argument read from <paramref name="arguments"/>, those the bound tree lists for the call, since the
    /// model answers nothing of <c>mark!</c> by itself. One the call packs with others is what it is.</summary>
    public JsExpr Handed(IEnumerable<IArgumentOperation> arguments, ExpressionSyntax argument, Func<JsExpr> convert) =>
        arguments.FirstOrDefault(bound => bound.ArgumentKind == ArgumentKind.Explicit && bound.Value.Syntax == argument) is { Parameter: { } parameter } handed
            ? Handed(handed.Value, parameter, convert)
            : convert();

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
