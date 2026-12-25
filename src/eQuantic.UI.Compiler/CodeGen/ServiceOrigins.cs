using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Reads where a value that stands in a service's place comes from, for <see cref="PassedServices"/>: through a local, a member
/// only its own type writes, a method or a property that answers it, and a private method's parameter, whose callers are all in
/// sight.
/// </summary>
/// <param name="service">The service the value stands for.</param>
/// <param name="isNobodys">Whether the build reads no registration of it, so its container hands none over.</param>
/// <param name="compilation">The build, which answers for the file a member is given its value in.</param>
internal sealed class ServiceOrigins(ITypeSymbol service, bool isNobodys, Compilation compilation)
{
    /// <summary>What each symbol followed so far answered, and nothing for one that is being followed: a value written from
    /// itself says nothing new.</summary>
    private readonly Dictionary<ISymbol, ServiceOrigin> _followed = new(SymbolEqualityComparer.Default);

    public ServiceOrigin Of(IOperation? value) => value switch
    {
        null => ServiceOrigin.Unknown,
        { ConstantValue: { HasValue: true, Value: null } } => ServiceOrigin.Null,
        IThrowOperation => ServiceOrigin.None,
        IDefaultValueOperation { Type: var type } => type is { IsValueType: true, OriginalDefinition.SpecialType: not SpecialType.System_Nullable_T }
            ? ServiceOrigin.Other
            : ServiceOrigin.Null,
        IConversionOperation { OperatorMethod: { } conversion } => Answer(conversion),
        IConversionOperation conversion => Of(conversion.Operand),
        IObjectCreationOperation or ITypeParameterObjectCreationOperation or IWithOperation or IInstanceReferenceOperation => ServiceOrigin.Other,
        IConditionalOperation { WhenFalse: { } otherwise } choice => Of(choice.WhenTrue) | Of(otherwise),
        ICoalesceOperation either => Or(Of(either.Value), either.WhenNull),
        ICoalesceAssignmentOperation either => Or(Of(either.Target), either.Value),
        ISwitchExpressionOperation choice => Any(choice.Arms.Select(arm => Of(arm.Value))),
        IConditionalAccessOperation access => ServiceOrigin.Null | Of(access.WhenNotNull),
        ISimpleAssignmentOperation assigned => Of(assigned.Value),
        IInvocationOperation call when ServiceProviderStrategy.IsAResolution(call.TargetMethod) => HandedFor(ResolvedBy(call)),
        IInvocationOperation call => Answer(call.TargetMethod),
        IParameterReferenceOperation { Parameter: var parameter } => OfParameter(parameter),
        ILocalReferenceOperation { Local: var local } => Followed(local, () => Given(local, ServiceOrigin.Unknown)),
        IFieldReferenceOperation { Field: var field } => OfField(field),
        IPropertyReferenceOperation { Property: var property } => OfProperty(property),
        _ => ServiceOrigin.Unknown,
    };

    private static ServiceOrigin Any(IEnumerable<ServiceOrigin> origins) => origins.Aggregate(ServiceOrigin.None, (all, one) => all | one);

    /// <summary>What a <c>??</c> answers: <paramref name="first"/>, unless it can be null. The container's own is not where the
    /// service is registered, on both sides, so what stands behind it never runs there: <c>log ?? NullLog.Instance</c>.</summary>
    private ServiceOrigin Or(ServiceOrigin first, IOperation second) =>
        first == ServiceOrigin.Container && !isNobodys ? first : (first & ~ServiceOrigin.Null) | Of(second);

    /// <summary>What the container hands out for <paramref name="asked"/>: this service's own, or another's.</summary>
    private ServiceOrigin HandedFor(ITypeSymbol? asked) => asked is null ? ServiceOrigin.Unknown
        : SymbolEqualityComparer.Default.Equals(asked, service) ? ServiceOrigin.Container
        : ServiceOrigin.Other;

    private static ITypeSymbol? ResolvedBy(IInvocationOperation call) => call.TargetMethod.TypeArguments is [var asked] ? asked
        : call.Arguments.Select(argument => argument.Value).OfType<ITypeOfOperation>().FirstOrDefault()?.TypeOperand;

    private ServiceOrigin OfParameter(IParameterSymbol parameter) => parameter.ContainingSymbol switch
    {
        IMethodSymbol { MethodKind: MethodKind.Constructor } constructor when constructor.ContainingType.IsUiComponent() && CapabilityRule.IsDependency(parameter)
            => Followed(parameter, () => HandedFor(parameter.Type) | Given(parameter, ServiceOrigin.None)),
        IMethodSymbol { MethodKind: MethodKind.LocalFunction } or IMethodSymbol { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Private }
            => Followed(parameter, () => Passed(parameter) | Given(parameter, ServiceOrigin.None)),
        _ => ServiceOrigin.Unknown,
    };

    /// <summary>A field that only the code of its own type writes: a private one, or one that is <c>readonly</c>.</summary>
    private ServiceOrigin OfField(IFieldSymbol field) =>
        IsInSource(field) && (field.DeclaredAccessibility == Accessibility.Private || field.IsReadOnly)
            ? Followed(field, () => Given(field, ServiceOrigin.Null))
            : ServiceOrigin.Unknown;

    /// <summary>A property that only the code of its own type writes, or one whose <c>get</c> says what it answers. One that a
    /// derived class may write again, or an interface's, answers what the build does not see.</summary>
    private ServiceOrigin OfProperty(IPropertySymbol property) =>
        !IsInSource(property) || MayBeAnothers(property) ? ServiceOrigin.Unknown
        : !PassedValues.IsAutomatic(property) ? property.GetMethod is { } getter ? Answer(getter) : ServiceOrigin.Unknown
        : property.SetMethod is null or { DeclaredAccessibility: Accessibility.Private } ? Followed(property, () => Given(property, ServiceOrigin.Null))
        : ServiceOrigin.Unknown;

    private static bool IsInSource(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Length > 0;

    private static bool MayBeAnothers(ISymbol member) => !member.IsStatic && member.ContainingType.TypeKind == TypeKind.Interface
        || (member.IsAbstract || member.IsVirtual || member.IsOverride) && !member.IsSealed && !member.ContainingType.IsSealed;

    /// <summary>What <paramref name="method"/> answers: what each <c>return</c> of its own does.</summary>
    private ServiceOrigin Answer(IMethodSymbol method)
    {
        if (!IsInSource(method) || method.IsAsync || MayBeAnothers(method)) return ServiceOrigin.Unknown;
        return Followed(method, () =>
        {
            var answered = new List<ExpressionSyntax>();
            foreach (var declaration in method.OriginalDefinition.ReadDeclarations().Select(part => part.GetSyntax()))
                answered.AddRange(declaration switch
                {
                    ArrowExpressionClauseSyntax arrow => [arrow.Expression],
                    MethodDeclarationSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                    LocalFunctionStatementSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                    AccessorDeclarationSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                    ConversionOperatorDeclarationSyntax { ExpressionBody: { } arrow } => [arrow.Expression],
                    _ => declaration.DescendantNodes(node => node == declaration || node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                        .OfType<ReturnStatementSyntax>().Select(answer => answer.Expression).OfType<ExpressionSyntax>(),
                });
            return answered.Count == 0 ? ServiceOrigin.Unknown : Any(answered.Select(Read));
        });
    }

    /// <summary>What the callers of a local function or of a private method pass for <paramref name="parameter"/>, whose place is
    /// their method's or their type's. One handed on as a value is called with what the build does not follow.</summary>
    private ServiceOrigin Passed(IParameterSymbol parameter)
    {
        var method = (IMethodSymbol)parameter.ContainingSymbol.OriginalDefinition;
        var passed = ServiceOrigin.None;
        foreach (var name in NamesOf(method))
        {
            ExpressionSyntax called = name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access : name;
            if (called.Parent is InvocationExpressionSyntax call && call.Expression == called && ModelOf(call)?.GetOperation(call) is IInvocationOperation bound)
                passed |= Any(bound.Arguments.Where(argument => argument.Parameter?.Ordinal == parameter.Ordinal).Select(argument => Of(argument.Value)));
            else
                passed |= ServiceOrigin.Unknown;
        }
        return passed;
    }

    /// <summary>What a local, a parameter or a member is given wherever its code writes it, or <paramref name="otherwise"/>
    /// where nothing does. One written in a way that is not read here (an <c>out</c> argument, a deconstruction) could hold
    /// anything.</summary>
    private ServiceOrigin Given(ISymbol symbol, ServiceOrigin otherwise)
    {
        var given = new List<ServiceOrigin>();
        foreach (var declaration in symbol.OriginalDefinition.ReadDeclarations().Select(part => part.GetSyntax()))
            switch (declaration)
            {
                case VariableDeclaratorSyntax { Initializer.Value: var value }:
                    given.Add(Read(value));
                    break;
                case PropertyDeclarationSyntax { Initializer.Value: var value }:
                    given.Add(Read(value));
                    break;
                case VariableDeclaratorSyntax or ParameterSyntax or PropertyDeclarationSyntax:
                    break;
                // `stars is { } known` names what it asks of.
                case SingleVariableDesignationSyntax { Parent: PatternSyntax { Parent: IsPatternExpressionSyntax asked } }:
                    given.Add(Read(asked.Expression));
                    break;
                // A foreach's, an inner pattern's and an `out var`'s are given what the build does not follow.
                default:
                    given.Add(ServiceOrigin.Unknown);
                    break;
            }
        foreach (var name in NamesOf(symbol.OriginalDefinition))
            if (IsWritten(name, out var value)) given.Add(value is null ? ServiceOrigin.Unknown : Read(value));
        return given.Count == 0 ? otherwise : Any(given);
    }

    /// <summary>Every place that names <paramref name="symbol"/> in the code that can write or call it: a local's method, and for
    /// a member, or a parameter of a constructor, which a primary one's members read, the type, out to the one that nests
    /// it.</summary>
    private IEnumerable<SimpleNameSyntax> NamesOf(ISymbol symbol)
    {
        ISymbol holder = symbol switch
        {
            ILocalSymbol or IMethodSymbol { MethodKind: MethodKind.LocalFunction } => symbol.ContainingSymbol,
            IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: not MethodKind.Constructor } method } => method,
            _ => symbol.ContainingType,
        };
        if (!IsInSource(holder) || holder is INamedTypeSymbol) holder = symbol.ContainingType;
        while (holder is INamedTypeSymbol { ContainingType: { } outer }) holder = outer;
        return holder.ReadDeclarations().SelectMany(part => part.GetSyntax().DescendantNodes()).OfType<SimpleNameSyntax>()
            .Where(name => name.Identifier.ValueText == symbol.Name && SymbolEqualityComparer.Default.Equals(Named(name), symbol));
    }

    /// <summary>What a name names, as it is declared: an extension method called on its receiver is the method it is.</summary>
    private ISymbol? Named(SimpleNameSyntax name) =>
        (ModelOf(name)?.GetSymbolInfo(name).Symbol is IMethodSymbol { ReducedFrom: { } whole } ? whole : ModelOf(name)?.GetSymbolInfo(name).Symbol)?.OriginalDefinition;

    /// <summary>Whether <paramref name="name"/> is what a write writes, with the <paramref name="value"/> it is given, or none
    /// where the write gives one the build does not read here.</summary>
    private static bool IsWritten(SimpleNameSyntax name, out ExpressionSyntax? value)
    {
        ExpressionSyntax target = name;
        while (target.Parent is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax or MemberBindingExpressionSyntax
               || (target.Parent is MemberAccessExpressionSyntax access && access.Name == target))
            target = (ExpressionSyntax)target.Parent;
        value = target.Parent is AssignmentExpressionSyntax assignment && assignment.Left == target ? assignment.Right : null;
        if (value is not null || target.Parent is RefExpressionSyntax || target.Parent is ArgumentSyntax { RefKindKeyword.RawKind: (int)SyntaxKind.RefKeyword or (int)SyntaxKind.OutKeyword })
            return true;
        while (target.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax tuple }) target = tuple;
        return target is TupleExpressionSyntax && (target.Parent is AssignmentExpressionSyntax deconstruction && deconstruction.Left == target
            || target.Parent is ForEachVariableStatementSyntax each && each.Variable == target);
    }

    /// <summary>The origin of what <paramref name="value"/> writes, past the parentheses and the <c>!</c> around it, which the
    /// bound tree has no node for.</summary>
    private ServiceOrigin Read(ExpressionSyntax value)
    {
        while (value is ParenthesizedExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression })
            value = value is ParenthesizedExpressionSyntax inner ? inner.Expression : ((PostfixUnaryExpressionSyntax)value).Operand;
        return Of(ModelOf(value)?.GetOperation(value));
    }

    private ServiceOrigin Followed(ISymbol symbol, Func<ServiceOrigin> follow)
    {
        symbol = symbol.OriginalDefinition;
        if (_followed.TryGetValue(symbol, out var known)) return known;
        _followed[symbol] = ServiceOrigin.None;
        return _followed[symbol] = follow();
    }

    private SemanticModel? ModelOf(SyntaxNode node) => compilation.ModelOf(node.SyntaxTree);
}
