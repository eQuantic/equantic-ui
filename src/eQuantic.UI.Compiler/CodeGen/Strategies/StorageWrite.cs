using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;

namespace eQuantic.UI.Compiler.CodeGen.Strategies;

/// <summary>
/// What a write into a value evaluates before the value is given its copy (#2846, #2886).
/// <para>
/// C# finds the storage a write names, evaluates what is written, and writes into the storage. The twin gives the storage
/// a copy of its value first (<see cref="ValueCopies"/>), so it names the storage more than once, and what it names has to
/// be found once: <c>d.Dots[d.Next()].X = 9</c> holds the array and the position, copies the element at that position and
/// writes it. And the copy comes last, right before the write, where evaluating what is written could change the storage
/// or keep the value it holds: in <c>dots[0].X += V()</c>, where <c>V</c> writes <c>dots[0]</c> too, the write went into the
/// value <c>V</c> had replaced, and was lost.
/// </para>
/// <para>
/// So what the write evaluates is listed in C#'s order (<see cref="Step"/>), and everything up to the last of them that has
/// to be evaluated first is held in a temporary, which every strategy reads in its place (<see cref="HeldNodes"/>). A write
/// whose names nothing moves, with a value that changes nothing, holds none, and is written as it reads.
/// </para>
/// </summary>
internal sealed class StorageWrite : IDisposable
{
    /// <summary>What a write evaluates, one at a time.</summary>
    /// <param name="Kind">What it is to the write.</param>
    /// <param name="Value">The bound expression.</param>
    /// <param name="Array">The element a position is of.</param>
    private readonly record struct Step(StepKind Kind, IOperation Value, IArrayElementReferenceOperation? Array = null);

    private enum StepKind
    {
        /// <summary>An object, an array or a key the storage is reached through.</summary>
        Part,

        /// <summary>The position of an array's element, checked where C# takes the element's address.</summary>
        Position,

        /// <summary>The element of a rectangular array the parts before it name, checked there too.</summary>
        Cell,

        /// <summary>The value the target holds, which a compound reads before its operand.</summary>
        Current,

        /// <summary>What is written, or handed to the method that writes.</summary>
        Value,
    }

    private readonly ConversionContext _context;
    private readonly SyntaxNode _node;
    private readonly List<JsExpr> _before = [];
    private readonly List<ExpressionSyntax> _held = [];
    private readonly List<Step> _steps = [];
    private readonly List<ISymbol> _path = [];
    private readonly List<ITypeSymbol> _elements = [];
    private readonly List<IOperation> _roots = [];

    private StorageWrite(SyntaxNode node, ConversionContext context)
    {
        _node = context.SemanticHelper.Original(node);
        _context = context;
    }

    /// <summary>What runs before the copies, in order.</summary>
    public IReadOnlyList<JsExpr> Before => _before;

    /// <summary>The value a compound's target held before its operand ran, or null where the write reads the target itself.</summary>
    public JsExpr? Current { get; private set; }

    /// <summary>Whether the write of a <c>??=</c> takes its value and the copies itself (<see cref="Coalesced"/>), since C#
    /// evaluates the value only where the target is null.</summary>
    public bool TakesItsCopies { get; private set; }

    /// <summary>
    /// What the write <paramref name="node"/> makes evaluates first, held until this is disposed, or null where
    /// <paramref name="node"/> writes into no value, or evaluates nothing the copies could come before.
    /// </summary>
    public static StorageWrite? Open(ExpressionSyntax node, ConversionContext context)
    {
        if (node is not (AssignmentExpressionSyntax or PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or InvocationExpressionSyntax
                or MemberAccessExpressionSyntax or ElementAccessExpressionSyntax or ConditionalAccessExpressionSyntax)
            || !context.Temporaries.CanBind || context.SemanticHelper.GetOperation(node) is not { } operation)
            return null;
        var write = new StorageWrite(node, context);
        if (!write.Lists(operation)) return null;
        write.Hold(operation is ICoalesceAssignmentOperation);
        if (write._before.Count > 0 || write.TakesItsCopies) return write;
        write.Dispose();
        return null;
    }

    /// <summary>
    /// The write of a <c>??=</c> whose value could change the storage: the value, the copies and the write, all of them only
    /// where <paramref name="read"/> is null.
    /// </summary>
    public JsExpr Coalesced(JsExpr read, JsExpr value, Func<JsExpr, JsExpr> write, IEnumerable<JsExpr> copies)
    {
        var name = Bound();
        return JsExpr.Binary(read, "??", JsExpr.Group(Sequence([JsExpr.Binary(name, "=", value), .. copies, write(name)])));
    }

    /// <summary>The expressions, one after the other, answering the last.</summary>
    internal static JsExpr Sequence(IEnumerable<JsExpr> expressions) =>
        expressions.Aggregate((before, next) => JsExpr.Binary(before, ",", next));

    public void Dispose() => _context.Held.Release(_held);

    /// <summary>Lists what the write evaluates, and answers whether it writes into a value something else can hold.</summary>
    private bool Lists(IOperation operation)
    {
        switch (operation)
        {
            case ISimpleAssignmentOperation { IsRef: false } assignment:
                if (!Names(assignment.Target)) return false;
                _steps.Add(new(StepKind.Value, assignment.Value));
                return true;
            case ICompoundAssignmentOperation compound:
                if (!Names(compound.Target)) return false;
                _steps.Add(new(StepKind.Current, compound.Target));
                _steps.Add(new(StepKind.Value, compound.Value));
                return true;
            case ICoalesceAssignmentOperation coalesce:
                if (!Names(coalesce.Target)) return false;
                _steps.Add(new(StepKind.Value, coalesce.Value));
                return true;
            case IEventAssignmentOperation subscription:
                if (!Names(subscription.EventReference)) return false;
                _steps.Add(new(StepKind.Value, subscription.HandlerValue));
                return true;
            case IIncrementOrDecrementOperation step:
                return Names(step.Target);
            // What the tail runs is evaluated once the receiver is found, behind the test.
            case IConditionalAccessOperation access when ValueCopies.ReceiverItWrites(access, _node, _context) is { } receiver:
                return Into(receiver);
            case IInvocationOperation call:
                return Runs(call, call.Instance, call.Arguments, VariableReference.TakenBy(call.TargetMethod));
            // A getter that writes its value is a call as well.
            case IPropertyReferenceOperation read when ValueCopies.StorageItWrites(read, _node, _context) is not null:
                return Runs(read, read.Instance, read.Arguments, takesReferences: false);
            case IImplicitIndexerReferenceOperation counted when ValueCopies.StorageItWrites(counted, _node, _context) is { } storage:
                var written = Into(storage);
                Keys(counted);
                return written;
            default:
                return false;
        }
    }

    /// <summary>
    /// A call: of a method that writes the value it is called on, whose arguments C# evaluates once it has found the value,
    /// or of the platform's with a member of a value by reference (<c>int.TryParse(text, out d.Dots[i].X)</c>). What a call hands
    /// as a reference is copied by the reference where it is written (<see cref="VariableReference"/>), and what names it is
    /// still evaluated in its turn here, between the arguments beside it: never its value, which the body reads when it does.
    /// </summary>
    private bool Runs(IOperation call, IOperation? receiver, IEnumerable<IArgumentOperation> arguments, bool takesReferences)
    {
        var writes = false;
        if (ValueCopies.StorageItWrites(call, _node, _context) is { } storage) writes = Into(storage);
        else if (receiver is not null) _steps.Add(new(StepKind.Value, receiver));
        foreach (var argument in arguments)
        {
            if (takesReferences && VariableReference.IsToAVariable(argument)) Reach(argument.Value);
            else if (argument.Parameter?.RefKind is not (RefKind.Out or RefKind.Ref)) Handed(argument, StepKind.Value);
            else writes |= Names(argument.Value);
        }
        return writes;
    }

    /// <summary>Lists what an argument evaluates: its value, each element of a <c>params</c> one that lists them, whose array
    /// has the whole call for its C#, and nothing for one the call leaves out.</summary>
    private void Handed(IArgumentOperation argument, StepKind kind)
    {
        if (argument.ArgumentKind == ArgumentKind.DefaultValue) return;
        IReadOnlyList<IOperation> values = BoundArguments.PackedElements(argument) is { } packed ? packed : [argument.Value];
        foreach (var value in values) _steps.Add(new(kind, value));
    }

    /// <summary>Lists the keys an indexer's entry is named by, one counted from the end by how far it counts.</summary>
    private void Keys(IOperation entry)
    {
        switch (entry)
        {
            case IPropertyReferenceOperation property:
                foreach (var key in property.Arguments) Handed(key, StepKind.Part);
                break;
            case IImplicitIndexerReferenceOperation { Argument: IUnaryOperation { OperatorKind: UnaryOperatorKind.Hat, Operand: var offset } }:
                _steps.Add(new(StepKind.Part, offset));
                break;
        }
    }

    /// <summary>Lists what C# evaluates to find the target, and answers whether it is a member of a value a variable, a field
    /// or an element holds.</summary>
    private bool Names(IOperation target)
    {
        if (ValueCopies.Owner(target) is { } value && ValueCopies.IsCopied(value.Type, _context) && ValueCopies.IsWrittenInto(target, _context))
        {
            var writes = Into(value);
            Keys(target);
            return writes;
        }
        Reach(target);
        return false;
    }

    /// <summary>Lists what C# evaluates to find <paramref name="storage"/>, a value the write is made into, and answers whether
    /// a copy is put there: the value a member of its own type writes is the call's already.</summary>
    private bool Into(IOperation storage)
    {
        Reach(storage);
        _roots.Add(RootOf(storage));
        for (var held = storage; held is not null; held = held is IFieldReferenceOperation { Instance: { Type.IsValueType: true } of } ? of : null)
        {
            if (SymbolOf(held) is { } symbol) _path.Add(symbol);
            else if (held is IArrayElementReferenceOperation { Type: { } type }) _elements.Add(type);
        }
        return storage is not IInstanceReferenceOperation;
    }

    private void Reach(IOperation storage)
    {
        switch (storage)
        {
            case IInstanceReferenceOperation or ILocalReferenceOperation or IParameterReferenceOperation or IDiscardOperation
                or IDeclarationExpressionOperation:
                break;
            case IFieldReferenceOperation or IPropertyReferenceOperation or IImplicitIndexerReferenceOperation or IEventReferenceOperation:
                if (ValueCopies.Owner(storage) is { } owner)
                {
                    if (ValueCopies.IsMutableValue(owner.Type)) Reach(owner);
                    else _steps.Add(new(StepKind.Part, owner));
                }
                Keys(storage);
                break;
            case IArrayElementReferenceOperation { Indices: [var position] } element:
                _steps.Add(new(StepKind.Part, element.ArrayReference));
                _steps.Add(new(StepKind.Position, position, element));
                break;
            case IArrayElementReferenceOperation cell:
                NamedBy(cell);
                _steps.Add(new(StepKind.Cell, cell, cell));
                break;
            default:
                _steps.Add(new(StepKind.Part, storage));
                break;
        }
    }

    /// <summary>Lists the array and the indices that name an element, one counted from the end by how far it counts.</summary>
    private void NamedBy(IArrayElementReferenceOperation element)
    {
        _steps.Add(new(StepKind.Part, element.ArrayReference));
        foreach (var index in element.Indices)
            _steps.Add(new(StepKind.Part, index is IUnaryOperation { OperatorKind: UnaryOperatorKind.Hat, Operand: var offset } ? offset : index));
    }

    /// <summary>Holds what has to be evaluated before the copies, and everything C# evaluates before that.</summary>
    private void Hold(bool lazily)
    {
        var changes = _steps.Any(step => step.Kind == StepKind.Value && Changes(step.Value));
        TakesItsCopies = lazily && changes;
        var last = _steps.FindLastIndex(step => step.Kind is StepKind.Part or StepKind.Position && !ValueCopies.Pure(step.Value, _context)
            || changes && (step.Kind == StepKind.Value) != lazily);
        for (var index = 0; index <= last; index++)
        {
            var step = _steps[index];
            if (step.Value.Syntax is not ExpressionSyntax syntax || step.Kind is StepKind.Part or StepKind.Value && Stays(step.Value)) continue;
            switch (step.Kind)
            {
                case StepKind.Cell:
                    _before.Add(JsExpr.Call(JsExpr.Member(ArrayOf(step.Array!), "at"), [.. step.Array!.Indices.Select(Converted)]));
                    break;
                case StepKind.Current:
                    // Read by a getter that writes the value, it writes a copy too, as the setter does after it.
                    if (ValueCopies.ReadingWrites(step.Value, _context)) _before.AddRange(ValueCopies.Before((ExpressionSyntax)_node, _context));
                    Current = Bound(_context.Converter.ConvertIr(syntax));
                    break;
                default:
                    var value = Bound(step.Kind == StepKind.Position ? Position(step.Array!, syntax) : _context.Converter.ConvertIr(syntax));
                    _context.Held.Hold(syntax, value, step.Kind == StepKind.Position);
                    _held.Add(syntax);
                    break;
            }
        }
    }

    private JsExpr Converted(IOperation operation) => _context.Converter.ConvertIr((ExpressionSyntax)operation.Syntax);

    /// <summary>The array an element is of: what the guard took, for the one a <c>?.</c> tail starts with.</summary>
    private JsExpr ArrayOf(IArrayElementReferenceOperation element) =>
        _context.Held.Guarded((ExpressionSyntax)element.Syntax) is ElementAccessExpressionSyntax guarded
            ? _context.Converter.ConvertIr(guarded.Expression)
            : Converted(element.ArrayReference);

    /// <summary>The position of an element, counted from the end where the C# counts it, and one its array has.</summary>
    private JsExpr Position(IArrayElementReferenceOperation element, ExpressionSyntax key)
    {
        _context.UsedHelpers.Add(Eq.Import);
        var array = ArrayOf(element);
        return JsExpr.Call(JsExpr.Identifier(Eq.ArrayIndex), array, key is PrefixUnaryExpressionSyntax hat && hat.IsKind(SyntaxKind.IndexExpression)
            ? JsExpr.Binary(JsExpr.Member(array, "length"), "-", _context.Converter.ConvertIr(hat.Operand))
            : _context.Converter.ConvertIr(key));
    }

    /// <summary>A temporary assigned <paramref name="value"/> before the copies.</summary>
    private JsExpr Bound(JsExpr value)
    {
        var name = Bound();
        _before.Add(JsExpr.Binary(name, "=", value));
        return name;
    }

    private JsExpr Bound()
    {
        var name = _context.Temporaries.Fresh();
        _context.Temporaries.Bind(name);
        return JsExpr.Identifier(name);
    }

    /// <summary>Whether reading <paramref name="value"/> after the rest of the write ran answers what it answered before: a
    /// constant, <c>this</c>, the receiver a guard took, a function, which runs nothing until it is called, and a variable
    /// the write does not change, which a guard reads again too.</summary>
    private bool Stays(IOperation value) => value switch
    {
        { ConstantValue.HasValue: true } or IInstanceReferenceOperation or IDelegateCreationOperation { Target: IAnonymousFunctionOperation } => true,
        IConversionOperation { IsImplicit: true, OperatorMethod: null } converted => Stays(converted.Operand),
        IConditionalAccessInstanceOperation { Syntax: var received } => !_context.Held.IsReadAgain(received) || StaysIn(_context.SemanticHelper.GetSymbol(received)),
        ILocalReferenceOperation { Local: var local } => StaysIn(local),
        IParameterReferenceOperation { Parameter: var parameter } => StaysIn(parameter),
        _ => false,
    };

    /// <summary>Whether a local or a parameter holds what it held, one by reference not told of. <c>this</c>, which has no such
    /// symbol, does.</summary>
    private bool StaysIn(ISymbol? variable) => variable switch
    {
        ILocalSymbol { RefKind: not RefKind.None } or IParameterSymbol { RefKind: not RefKind.None } => false,
        ILocalSymbol or IParameterSymbol => IsLeft(variable),
        _ => true,
    };

    /// <summary>Whether nothing the write evaluates assigns the variable: the write itself, and a function that holds it,
    /// which a call the write makes could run.</summary>
    private bool IsLeft(ISymbol variable) =>
        _context.SemanticHelper.FlowOf(_node) is { } flow && !flow.WrittenInside.Contains(variable, SymbolEqualityComparer.Default)
        && !IsCaptured(variable);

    /// <summary>
    /// Whether evaluating <paramref name="value"/> could change the storage the write is made into, or keep the value it
    /// holds: it reads that value whole (<c>p.Items = [p]</c>), writes the variable it is in, itself or a value inside it
    /// (<c>p.Last = p.Cursor.Advance()</c>), or runs code, or writes a field, where the storage is one other code reaches.
    /// </summary>
    private bool Changes(IOperation value)
    {
        foreach (var operation in Evaluated(value))
        {
            if (ValueCopies.IsCopied(operation.Type, _context) && IsOnThePath(operation) && !ReadsAMember(operation)) return true;
            if (WrittenBy(operation).Select(RootOf).Any(written => SymbolOf(written) is ILocalSymbol or IParameterSymbol
                ? _roots.Any(root => Same(SymbolOf(root), SymbolOf(written))) : _roots.Any(IsReached)))
                return true;
            if (RunsCode(operation) && _roots.Any(IsReached)) return true;
        }
        return false;
    }

    /// <summary>What evaluating <paramref name="value"/> evaluates: all of it but the body of a function, which runs when it
    /// is called.</summary>
    private static IEnumerable<IOperation> Evaluated(IOperation value) =>
        value is IAnonymousFunctionOperation ? [] : value.ChildOperations.SelectMany(Evaluated).Prepend(value);

    private bool IsOnThePath(IOperation operation) => operation is IArrayElementReferenceOperation { Type: { } element }
        ? _elements.Contains(element, SymbolEqualityComparer.Default)
        : SymbolOf(operation) is { } symbol && _path.Contains(symbol, SymbolEqualityComparer.Default);

    /// <summary>Whether a value is asked only for a member, one that runs no code of the value's.</summary>
    private static bool ReadsAMember(IOperation value) => value.Parent switch
    {
        IFieldReferenceOperation => true,
        IPropertyReferenceOperation property => property.Property.IsAutoProperty(),
        _ => false,
    };

    /// <summary>The storage an operation of the value writes: what it assigns, and what a method that writes its value, or a
    /// getter, is called on.</summary>
    private IEnumerable<IOperation> WrittenBy(IOperation operation) =>
        ValueCopies.StorageItWrites(operation, operation.Syntax, _context) is { } storage ? [storage] : ValueCopies.Targets(operation);

    /// <summary>Where storage starts: the variable, or the object or the array it is in.</summary>
    private static IOperation RootOf(IOperation storage) =>
        ValueCopies.Owner(storage) is { Type.IsValueType: true } value ? RootOf(value) : storage;

    private static ISymbol? SymbolOf(IOperation storage) => storage switch
    {
        ILocalReferenceOperation local => local.Local,
        IParameterReferenceOperation parameter => parameter.Parameter,
        IFieldReferenceOperation field => field.Field,
        _ => null,
    };

    private static bool Same(ISymbol? one, ISymbol? other) => SymbolEqualityComparer.Default.Equals(one, other);

    /// <summary>Whether code the write runs could reach the storage: any but a variable no function holds.</summary>
    private bool IsReached(IOperation root) => root switch
    {
        ILocalReferenceOperation { Local: { RefKind: RefKind.None } local } => IsCaptured(local),
        IParameterReferenceOperation { Parameter: { RefKind: RefKind.None } parameter } => IsCaptured(parameter),
        _ => true,
    };

    /// <summary>Whether a function of the member around the write holds the variable, as the data flow of the member's body
    /// says; it may, where the model cannot be asked, and a primary constructor's parameter is a field.</summary>
    private bool IsCaptured(ISymbol variable)
    {
        var body = _node.Ancestors().TakeWhile(around => around is not TypeDeclarationSyntax).LastOrDefault(around =>
            around is BlockSyntax or ExpressionSyntax { Parent: ArrowExpressionClauseSyntax or EqualsValueClauseSyntax });
        return body is null || _context.SemanticHelper.FlowOf(body) is not { } flow
            || flow.Captured.Contains(variable, SymbolEqualityComparer.Default)
            || variable is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } } && !IsInAConstructor;
    }

    private bool IsInAConstructor => _node.Ancestors().Any(around => around is ConstructorDeclarationSyntax);

    /// <summary>
    /// Whether an operation runs code the app wrote, which could write anything it reaches: anything but what is listed here,
    /// C#'s own operations and the platform's, called with nothing of the app's to call back.
    /// </summary>
    private static bool RunsCode(IOperation operation) => operation switch
    {
        ILiteralOperation or IInstanceReferenceOperation or ILocalReferenceOperation or IParameterReferenceOperation
            or IFieldReferenceOperation or IArrayElementReferenceOperation or IArrayCreationOperation or IArrayInitializerOperation
            or ITupleOperation or IDefaultValueOperation or ITypeOfOperation or ISizeOfOperation or INameOfOperation
            or IConditionalOperation or ICoalesceOperation or IConditionalAccessOperation or IConditionalAccessInstanceOperation
            or IIsTypeOperation or IAnonymousFunctionOperation or IDelegateCreationOperation
            or IMethodReferenceOperation or IArgumentOperation or IDiscardOperation or IDeclarationExpressionOperation => false,
        ISimpleAssignmentOperation or ICoalesceAssignmentOperation => false,
        IPropertyReferenceOperation { Property: var property } read => IsThePlatforms(property.ContainingType)
            ? !IsInert(read.Instance, read.Arguments)
            : !property.IsAutoProperty() || MayBeOverridden(property),
        IConversionOperation conversion => IsTheApps(conversion.OperatorMethod),
        IUnaryOperation unary => IsTheApps(unary.OperatorMethod),
        IIncrementOrDecrementOperation step => IsTheApps(step.OperatorMethod),
        ICompoundAssignmentOperation compound => IsTheApps(compound.OperatorMethod) || !CallsNothing(compound.Value),
        IBinaryOperation binary => IsTheApps(binary.OperatorMethod) || !CallsNothing(binary.LeftOperand) || !CallsNothing(binary.RightOperand),
        IInterpolatedStringOperation or IInterpolatedStringTextOperation => false,
        IInterpolationOperation hole => !CallsNothing(hole.Expression),
        IObjectCreationOperation { Constructor: { } constructor } created => IsTheApps(constructor) || !IsInert(null, created.Arguments),
        IInvocationOperation call => IsTheApps(call.TargetMethod) || !IsInert(call.Instance, call.Arguments),
        _ => true,
    };

    /// <summary>Whether a member of the platform's runs nothing of the app's: neither what it is called on nor what it is
    /// handed could call the app back.</summary>
    private static bool IsInert(IOperation? receiver, IReadOnlyList<IArgumentOperation> arguments) =>
        (receiver is null || CallsNothing(receiver)) && arguments.All(argument => CallsNothing(argument.Value));

    /// <summary>
    /// Whether nothing asked of a value runs the app's code: a number, a text, a list of them. A function runs it, and so does
    /// what keeps one to run later: a <c>Lazy</c>, and a query, whose type is a sequence's interface. A value typed as an
    /// interface, an abstract class or <c>object</c> may be of a class of the app's. What a conversion that calls nothing is
    /// made from says more than what it is made to: a list handed to <c>string.Join</c> is a list.
    /// </summary>
    private static bool CallsNothing(IOperation value)
    {
        while (value is IConversionOperation { OperatorMethod: null } converted) value = converted.Operand;
        return value.ConstantValue.HasValue || CallsNothing(value.Type);
    }

    private static bool CallsNothing(ITypeSymbol? type) => type switch
    {
        null => true,
        IArrayTypeSymbol array => CallsNothing(array.ElementType),
        INamedTypeSymbol { TypeKind: TypeKind.Interface or TypeKind.Delegate } or INamedTypeSymbol { IsAbstract: true }
            or INamedTypeSymbol { SpecialType: SpecialType.System_Object } or INamedTypeSymbol { MetadataName: "Lazy`1" } => false,
        INamedTypeSymbol named => BoundaryShape.IsPlatform(named) && named.TypeArguments.All(CallsNothing),
        _ => false,
    };

    /// <summary>Whether a class that derives from the property's may give it accessors of its own.</summary>
    private static bool MayBeOverridden(IPropertySymbol property) =>
        (property.IsVirtual || property is { IsOverride: true, IsSealed: false }) && !property.ContainingType.IsSealed;

    private static bool IsTheApps(IMethodSymbol? method) => method is not null && !IsThePlatforms(method.ContainingType);

    /// <summary>Whether a type is the platform's, and what it holds too: a list of the app's rows answers with the rows'
    /// own members.</summary>
    private static bool IsThePlatforms(ITypeSymbol? type) => type switch
    {
        null => true,
        IArrayTypeSymbol array => IsThePlatforms(array.ElementType),
        INamedTypeSymbol named => BoundaryShape.IsPlatform(named) && named.TypeArguments.All(IsThePlatforms),
        _ => false,
    };
}
