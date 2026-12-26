using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;

/// <summary>
/// What a call with arguments by reference takes BEFORE it runs, in the order C# takes it (#2672).
/// <para>
/// C# takes the place an argument names where the argument is written: <c>Step(ref Line[N])</c> refers to one element of
/// one array, whatever the method does to <c>Line</c> and <c>N</c>. JavaScript has no reference, so the call is handed the
/// value and writes it back after (<see cref="OutParameters"/>), and a place named again for that is another element where
/// the call moved a name it is written with. So the place is held, its receiver and its position in one value, and both the
/// read and the write go through it. One nothing can move, <c>ref cells[i]</c> over two locals no other code writes, is
/// named again, as it reads best.
/// </para>
/// <para>
/// Holding a place before the call takes it ahead of the arguments written before it, so the ones that would notice are
/// held too, the receiver included: one that runs code, and one that reads what a later one changes. And what a reference
/// refers to is read by the method, after every argument ran, so an argument written after one that could change it is held
/// as well, and the value is read when the call is made.
/// </para>
/// </summary>
internal sealed class TakenArguments
{
    /// <summary>What a call with no argument by reference takes: nothing.</summary>
    public static readonly TakenArguments None = new();

    private static readonly IReadOnlySet<ISymbol> Nothing = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

    private readonly Dictionary<ArgumentSyntax, JsExpr> _held = [];
    private readonly Dictionary<ArgumentSyntax, IReadOnlyList<ValueCopies.Holder>> _holders = [];
    private readonly List<JsExpr> _assignments = [];

    /// <summary>The object the method is called on as it was taken, or null where the call reads its own.</summary>
    public JsExpr? Receiver { get; private set; }

    /// <summary>The delegate the call runs as it was taken, or null where the call reads its own.</summary>
    public JsExpr? Delegate { get; private set; }

    /// <summary>The arguments whose value the method reads through a reference, after every argument ran.</summary>
    public IReadOnlySet<ArgumentSyntax> References { get; private init; } = new HashSet<ArgumentSyntax>();

    /// <summary>What <paramref name="argument"/> was taken as, or null where it is read from its own C#.</summary>
    public JsExpr? Of(ArgumentSyntax argument) => _held.GetValueOrDefault(argument);

    /// <summary>The mutable values the place <paramref name="written"/> names is a member of, outermost first: by the
    /// place as it was taken, or by its own C# where it is read from that. Asked by the argument the call was converted
    /// with: behind <c>?.</c> and in a query a call is built again, and <paramref name="argument"/> knows the one the C#
    /// has.</summary>
    public IReadOnlyList<ValueCopies.Holder> HoldersOf(ArgumentSyntax written, IArgumentOperation argument, ConversionContext context) =>
        _holders.TryGetValue(written, out var held) ? held : ValueCopies.HoldersOf(argument, context);

    /// <summary><paramref name="call"/> once all of it was taken: <c>($n0 = …, $n1 = …, call)</c>.</summary>
    public JsExpr Before(JsExpr call) => _assignments.Count == 0 ? call
        : JsExpr.Group(_assignments.Append(call).Aggregate((before, next) => JsExpr.Binary(before, ",", next)));

    /// <summary>What the call of a method the compiler emits takes before it runs.</summary>
    public static TakenArguments Of(InvocationExpressionSyntax invocation, ConversionContext context)
    {
        var arguments = invocation.ArgumentList.Arguments;
        if (!arguments.Any(IsByReference)) return None;

        var names = new CallNames(invocation, context);
        var places = arguments.Select(argument => IsAPlace(argument) ? PlaceOf(argument.Expression, argument, names, context) : null).ToList();

        // The last one to take: a place the call could move, or what could change the value a reference written before it
        // refers to.
        var last = -1;
        var referred = false;
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (places[index] is not null || referred && !IsByReference(argument) && !IsStill(argument.Expression, context)
                && Stepped(argument.Expression, context) is not { Count: 0 })
                last = index;
            referred |= argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.InKeyword
                && !names.Stay(argument.Expression, argument);
        }

        var taken = new TakenArguments
        {
            References = arguments.Where(argument => argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.InKeyword).ToHashSet(),
        };
        if (last < 0) return taken;

        // Read from the last to the first: one is taken where it runs code or changes a name itself, or where one taken
        // after it changes what it reads.
        var called = DelegateOf(invocation, context);
        var receiver = called is null ? (invocation.Expression as MemberAccessExpressionSyntax)?.Expression
            : names.Stay(called) ? null : called;
        var order = new Stack<int>();
        var stepped = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var runs = false;
        for (var index = last; index >= -1; index--)
        {
            var expression = index < 0 ? receiver : arguments[index].Expression;
            if (expression is null || index >= 0 && places[index] is null && IsByReference(arguments[index]) || IsStill(expression, context)) continue;
            var own = Stepped(expression, context);
            if ((index < 0 || places[index] is null) && own is { Count: 0 } && !runs && !Reads(expression, stepped, context)) continue;
            order.Push(index);
            if (own is null) runs = true;
            else stepped.UnionWith(own);
        }

        foreach (var index in order)
        {
            if (index < 0)
            {
                var held = taken.Hold(context.Converter.ConvertIr(receiver!), context);
                if (called is null) taken.Receiver = held;
                else taken.Delegate = held;
            }
            else if (places[index] is { } place)
            {
                var held = Place.ThroughHeld(JsExprWriter.Write(taken.Hold(place.Held, context)));
                taken._held[arguments[index]] = JsExpr.Opaque(held + place.Inside);
                taken._holders[arguments[index]] = [.. place.Values.Select(value => new ValueCopies.Holder(value.Type, JsExpr.Opaque(held + value.At)))];
            }
            else
                taken._held[arguments[index]] = BoundArguments.Convert(arguments[index], context) switch
                {
                    JsSpread spread => JsExpr.Spread(taken.Hold(spread.Operand, context)),
                    var value => taken.Hold(value, context),
                };
        }
        return taken;
    }

    /// <summary>A temporary holding <paramref name="value"/>, assigned before the call, after what was held before it.</summary>
    public JsExpr Hold(JsExpr value, ConversionContext context)
    {
        var name = context.Temporaries.Fresh();
        context.Temporaries.Bind(name);
        _assignments.Add(JsExpr.Binary(JsExpr.Identifier(name), "=", value));
        return JsExpr.Identifier(name);
    }

    private static bool IsByReference(ArgumentSyntax argument) => !argument.RefKindKeyword.IsKind(SyntaxKind.None);

    /// <summary>Whether an argument names a place that is already there: a variable an <c>out</c> declares and a discard name none.</summary>
    private static bool IsAPlace(ArgumentSyntax argument) =>
        IsByReference(argument) && argument.Expression is not (DeclarationExpressionSyntax or IdentifierNameSyntax);

    /// <summary>The delegate the call runs, which C# reads before the arguments: <c>step</c> in <c>step(ref a[i])</c>,
    /// <c>row.Changed</c> in <c>row.Changed(ref a[i])</c> and in <c>row.Changed.Invoke(ref a[i])</c>. Null for a method, and
    /// for one a <c>?.</c> reads, which its own conversion takes.</summary>
    private static ExpressionSyntax? DelegateOf(InvocationExpressionSyntax invocation, ConversionContext context)
    {
        if (context.SemanticHelper.GetSymbol(invocation) is not IMethodSymbol { MethodKind: MethodKind.DelegateInvoke }) return null;
        return invocation.Expression switch
        {
            MemberBindingExpressionSyntax => null,
            MemberAccessExpressionSyntax asked when context.SemanticHelper.GetSymbol(asked) is IMethodSymbol => asked.Expression,
            var value => value,
        };
    }

    /// <summary>
    /// The place <paramref name="target"/> names, as the one value to hold (<c>[receiver, position]</c>, which
    /// <see cref="Place.ThroughHeld"/> reads and writes through), what follows it and the mutable values it goes through,
    /// each by what follows the held place to it, outermost first; or null where it is named again: a variable, and an
    /// element or a field whose names nothing moves. A field of a struct is inside the place the struct
    /// is in, <c>ref cells[N].X</c>, since C# refers to the storage and never to the value.
    /// </summary>
    private static (JsExpr Held, string Inside, IReadOnlyList<(ITypeSymbol Type, string At)> Values)? PlaceOf(ExpressionSyntax target, ArgumentSyntax argument, CallNames names, ConversionContext context)
    {
        target = target.Bare();
        if (Place.HeldFor(target, context) is { } computed) return (computed, "", []);
        var receiver = target switch
        {
            ElementAccessExpressionSyntax access => access.Expression,
            MemberAccessExpressionSyntax member => member.Expression,
            _ => null,
        };
        if (receiver is null) return null;
        var inAStruct = target is MemberAccessExpressionSyntax && context.SemanticHelper.GetType(receiver) is { IsValueType: true };
        IEnumerable<ExpressionSyntax> written = target is ElementAccessExpressionSyntax { ArgumentList.Arguments: var keys }
            ? keys.Select(key => key.Expression).Prepend(receiver) : [receiver];
        if (!inAStruct && written.All(part => names.Stay(part, argument))) return null;

        var (from, at, inside) = context.Converter.ConvertIr(target) switch
        {
            JsIndex index => (index.Target, index.IndexExpression, $"[{JsExprWriter.Write(index.IndexExpression)}]"),
            JsMember member => (member.Target, JsExpr.Literal($"'{member.Name}'"), "." + member.Name),
            _ => (null, null, ""),
        };
        if (from is null || at is null) return null;
        if (!inAStruct) return (JsExpr.Array([from, at]), "", []);
        if (PlaceOf(receiver, argument, names, context) is not { } outer) return null;
        return (outer.Held, outer.Inside + inside, context.SemanticHelper.GetType(receiver) is { } type && ValueCopies.IsMutableValue(type)
            ? [.. outer.Values, (type, outer.Inside)] : outer.Values);
    }

    /// <summary>Whether <paramref name="expression"/> answers the same wherever it is evaluated, and changes nothing: a
    /// constant, <c>this</c>, a type, a function, which runs nothing until it is called, and what the write around the call
    /// evaluated already (<see cref="StorageWrite"/>).</summary>
    private static bool IsStill(ExpressionSyntax expression, ConversionContext context) =>
        context.Held.Of(expression) is not null || expression is ThisExpressionSyntax or BaseExpressionSyntax or LiteralExpressionSyntax or AnonymousFunctionExpressionSyntax
        || context.SemanticHelper.TryGetConstantValue(expression, out _)
        || context.SemanticHelper.GetSymbol(expression) is INamedTypeSymbol or INamespaceSymbol;

    /// <summary>Whether <paramref name="expression"/> reads one of <paramref name="variables"/>.</summary>
    private static bool Reads(ExpressionSyntax expression, IReadOnlySet<ISymbol> variables, ConversionContext context) =>
        variables.Count > 0 && expression.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(name => context.SemanticHelper.GetSymbol(name) is { } symbol && variables.Contains(symbol));

    /// <summary>The locals and the parameters evaluating <paramref name="expression"/> steps (<c>i++</c>), where that is all it
    /// changes, none where it only reads, and null where it runs code of its own, which can change anything.</summary>
    private static IReadOnlySet<ISymbol>? Stepped(ExpressionSyntax expression, ConversionContext context)
    {
        IReadOnlySet<ISymbol>? All(params IEnumerable<ExpressionSyntax> parts)
        {
            var stepped = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (var part in parts)
            {
                if (Stepped(part, context) is not { } own) return null;
                stepped.UnionWith(own);
            }
            return stepped;
        }
        // C#'s own operator over numbers, never one a type declares, nor a text's, which writes its operands.
        bool IsArithmetic(ExpressionSyntax operation) => context.SemanticHelper.GetOperation(operation) is
            IBinaryOperation { OperatorMethod: null, Type.IsValueType: true } or IUnaryOperation { OperatorMethod: null }
            or IIncrementOrDecrementOperation { OperatorMethod: null } or IConversionOperation { Conversion: { IsNumeric: true, IsUserDefined: false } };

        switch (expression)
        {
            case ThisExpressionSyntax or BaseExpressionSyntax or LiteralExpressionSyntax:
                return Nothing;
            case IdentifierNameSyntax name:
                return context.SemanticHelper.GetSymbol(name) is IPropertySymbol ? null : Nothing;
            case MemberAccessExpressionSyntax member:
                return context.SemanticHelper.GetSymbol(member) is IPropertySymbol property && !IsALength(property) ? null : All(member.Expression);
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax asked } bound
                when context.SemanticHelper.GetSymbol(bound) is IMethodSymbol { Name: "GetLength" or "GetLowerBound" or "GetUpperBound", ContainingType.SpecialType: SpecialType.System_Array }:
                return All([asked.Expression, .. bound.ArgumentList.Arguments.Select(dimension => dimension.Expression)]);
            case ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }:
                return All(expression.Bare());
            case ElementAccessExpressionSyntax access when context.SemanticHelper.GetSymbol(access) is not IPropertySymbol:
                return All([access.Expression, .. access.ArgumentList.Arguments.Select(key => key.Expression)]);
            case PrefixUnaryExpressionSyntax hat when hat.IsKind(SyntaxKind.IndexExpression):
                return All(hat.Operand);
            case PostfixUnaryExpressionSyntax { Operand: IdentifierNameSyntax variable } when IsArithmetic(expression):
                return Step(variable);
            case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } step:
                return step.Operand is IdentifierNameSyntax stepping && IsArithmetic(step) ? Step(stepping) : null;
            case PrefixUnaryExpressionSyntax unary when IsArithmetic(unary):
                return All(unary.Operand);
            case BinaryExpressionSyntax binary when IsArithmetic(binary):
                return All(binary.Left, binary.Right);
            case CastExpressionSyntax cast when IsArithmetic(cast):
                return All(cast.Expression);
            default:
                return null;
        }

        IReadOnlySet<ISymbol>? Step(IdentifierNameSyntax variable) =>
            context.SemanticHelper.GetSymbol(variable) is { } symbol
            && symbol is ILocalSymbol { RefKind: RefKind.None } or IParameterSymbol { RefKind: RefKind.None }
                ? new HashSet<ISymbol>(SymbolEqualityComparer.Default) { symbol }
                : null;
        static bool IsALength(IPropertySymbol property) =>
            property is { Name: "Length" or "Rank", ContainingType.SpecialType: SpecialType.System_Array or SpecialType.System_String };
    }
}
