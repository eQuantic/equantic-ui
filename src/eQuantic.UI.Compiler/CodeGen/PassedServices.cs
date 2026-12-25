using System.Collections.Immutable;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Invocation;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What a component is handed in a service's place, by a construction site or a base call (#2868). The twin takes the
/// service from the browser's container, so the argument is left out of the call, which is right for the container's own
/// (<c>new BalanceCard(ledger)</c>, in a component that took <c>ledger</c> itself). An argument that is not the
/// container's was left out all the same, in silence: <c>new Row(new Five(), "a")</c> drew with <c>Five</c> on the server
/// and without it in the browser. The build refuses it (EQ2116).
/// </summary>
internal static class PassedServices
{
    /// <summary>Where a value comes from, from what says the least against an argument to what says the most: what a
    /// value of two origins, a conditional's, is taken for is the last.</summary>
    private enum Origin
    {
        /// <summary>Null, which stands for the service the container does not have.</summary>
        Nothing,

        /// <summary>The container handed it: a component's own dependency, or an answer of <c>GetService</c>.</summary>
        Container,

        /// <summary>The build cannot tell: a method's parameter, a member another type may write.</summary>
        Unknown,

        /// <summary>The code made it.</summary>
        Made,
    }

    /// <summary>
    /// Refuses each argument that stands in a service's place and is not the container's: one the code made, wherever the
    /// service is registered, and one the build cannot tell of where the service is the app's and nobody registers it,
    /// since no container could have handed that one either.
    /// </summary>
    /// <param name="constructor">The component's constructor that is called.</param>
    /// <param name="arguments">The arguments the call binds, or none where the call is not bound.</param>
    /// <param name="registrations">What the app registers, as far as the build read.</param>
    /// <param name="compilation">The build, which answers for the file a member was given its value in.</param>
    /// <param name="report">Takes the refusal, at the argument.</param>
    public static void Check(IMethodSymbol constructor, ImmutableArray<IArgumentOperation> arguments,
        ServiceRegistrations registrations, Compilation? compilation, Action<SyntaxNode, ConversionSeverity, string, string> report)
    {
        if (arguments.IsDefaultOrEmpty || compilation is null) return;
        foreach (var argument in arguments)
        {
            if (argument is not { ArgumentKind: ArgumentKind.Explicit, Parameter: { } parameter } || !CapabilityRule.IsDependency(parameter)) continue;
            var isNobodys = registrations.WasRead && registrations.IsTheAppsToRegister(parameter.Type)
                && registrations.All(parameter.Type.Name).Count == 0;
            var origin = new Origins(compilation).Of(argument.Value);
            if (origin == Origin.Made || (origin == Origin.Unknown && isNobodys))
                report(argument.Syntax, ConversionSeverity.Error, "EQ2116", Refusal(constructor.ContainingType.Name, parameter, isNobodys));
        }
    }

    private static string Refusal(string component, IParameterSymbol parameter, bool isNobodys)
    {
        var service = parameter.Type.Name;
        var marked = parameter.Type.OriginalDefinition.Locations.Any(location => location.IsInSource)
            ? $"mark {service} with [NotAService] if it is a value whoever draws {component} passes"
            : null;
        var pass = $"pass the container's, which a constructor parameter or GetService<{service}>() hands over";
        var ways = isNobodys
            ? $"Either {marked}, or register it in Program.cs with builder.Services.AddSingleton<{service}, TImplementation>() "
                + $"(or AddScoped, AddTransient) and {pass}."
            : marked is null ? $"{char.ToUpperInvariant(pass[0])}{pass[1..]}." : $"Either {pass}, or {marked}.";
        return $"'{parameter.Name}' of {component} is {service}, which the browser takes from the container whatever is passed, so what "
            + $"is passed here would be used on the server alone{(isNobodys ? ", and the app registers none" : "")}. {ways}";
    }

    /// <summary>Reads where a value comes from, following a local and a member its type alone writes to what they are
    /// given.</summary>
    private sealed class Origins(Compilation compilation)
    {
        private readonly HashSet<ISymbol> _followed = new(SymbolEqualityComparer.Default);

        public Origin Of(IOperation? value) => value switch
        {
            null => Origin.Unknown,
            { ConstantValue: { HasValue: true, Value: null } } or IDefaultValueOperation => Origin.Nothing,
            IConversionOperation conversion => Of(conversion.Operand),
            IParenthesizedOperation parenthesized => Of(parenthesized.Operand),
            IObjectCreationOperation or IAnonymousFunctionOperation => Origin.Made,
            IConditionalOperation choice => Last(Of(choice.WhenTrue), Of(choice.WhenFalse)),
            ICoalesceOperation either => Last(Of(either.Value), Of(either.WhenNull)),
            ISwitchExpressionOperation choice => Last([.. choice.Arms.Select(arm => Of(arm.Value))]),
            ISimpleAssignmentOperation assigned => Of(assigned.Value),
            IInvocationOperation call => ServiceProviderStrategy.IsAResolution(call.TargetMethod) ? Origin.Container : Origin.Unknown,
            IParameterReferenceOperation { Parameter: { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } } parameter }
                when parameter.ContainingType.IsUiComponent() && CapabilityRule.IsDependency(parameter) => GivenTo(parameter, Origin.Container),
            ILocalReferenceOperation local => GivenTo(local.Local, null),
            IFieldReferenceOperation field when IsItsTypes(field.Field) => GivenTo(field.Field, Origin.Nothing),
            IPropertyReferenceOperation property when IsItsTypes(property.Property) => GivenTo(property.Property, Origin.Nothing),
            _ => Origin.Unknown,
        };

        private static Origin Last(params Origin[] origins) => origins.Length == 0 ? Origin.Unknown : origins.Max();

        /// <summary>Whether only the code of the member's own type writes it, in source the build reads: a private field or one
        /// that is <c>readonly</c>, and an automatic property whose setter is private or absent.</summary>
        private static bool IsItsTypes(ISymbol member) => !member.DeclaringSyntaxReferences.IsEmpty && member switch
        {
            IFieldSymbol field => field.DeclaredAccessibility == Accessibility.Private || field.IsReadOnly,
            IPropertySymbol property => property.SetMethod is null or { DeclaredAccessibility: Accessibility.Private }
                && property.DeclaringSyntaxReferences.All(part => part.GetSyntax() is PropertyDeclarationSyntax { ExpressionBody: null, AccessorList: { } list }
                    && list.Accessors.All(accessor => accessor is { Body: null, ExpressionBody: null })),
            _ => false,
        };

        /// <summary>The origin of what a local, a parameter or a member is given wherever its code writes it, over what it holds
        /// before: <paramref name="start"/>, or nothing the build knows where a local has none. One written in a way that is
        /// not read here (an <c>out</c> argument, a deconstruction) could hold anything.</summary>
        private Origin GivenTo(ISymbol symbol, Origin? start)
        {
            // A value written from itself says nothing new.
            if (!_followed.Add(symbol)) return Origin.Nothing;
            var given = new List<Origin>();
            if (start is { } known) given.Add(known);
            foreach (var declaration in symbol.DeclaringSyntaxReferences.Select(part => part.GetSyntax()))
                if (InitializerOf(declaration) is { } initializer) given.Add(Read(initializer.Value));
                // A foreach's, a pattern's and an `out var`'s are given what the build does not follow.
                else if (declaration is not (VariableDeclaratorSyntax or ParameterSyntax or PropertyDeclarationSyntax)) given.Add(Origin.Unknown);
            foreach (var name in WhereItIsWritten(symbol).DeclaringSyntaxReferences.SelectMany(part => part.GetSyntax().DescendantNodes()).OfType<IdentifierNameSyntax>())
                if (name.Identifier.ValueText == symbol.Name && IsWritten(name, out var value)
                    && SymbolEqualityComparer.Default.Equals(ModelOf(name)?.GetSymbolInfo(name).Symbol, symbol))
                    given.Add(value is null ? Origin.Unknown : Read(value));
            _followed.Remove(symbol);
            return Last([.. given]);
        }

        /// <summary>What holds every write of <paramref name="symbol"/>: a local's method, and for a member, or a parameter of a
        /// constructor, which a primary one's members read, the type, out to the one that nests it.</summary>
        private static ISymbol WhereItIsWritten(ISymbol symbol)
        {
            if (symbol is ILocalSymbol { ContainingSymbol: { DeclaringSyntaxReferences.IsEmpty: false } method }) return method;
            var type = symbol.ContainingType;
            while (type.ContainingType is { } outer) type = outer;
            return type;
        }

        private static EqualsValueClauseSyntax? InitializerOf(SyntaxNode declaration) => declaration switch
        {
            VariableDeclaratorSyntax variable => variable.Initializer,
            PropertyDeclarationSyntax property => property.Initializer,
            _ => null,
        };

        /// <summary>Whether <paramref name="name"/> is what a write writes, with the <paramref name="value"/> it is given, or none
        /// where the write gives one the build does not read here.</summary>
        private static bool IsWritten(IdentifierNameSyntax name, out ExpressionSyntax? value)
        {
            ExpressionSyntax target = name;
            while (target.Parent is ParenthesizedExpressionSyntax || (target.Parent is MemberAccessExpressionSyntax access && access.Name == target))
                target = (ExpressionSyntax)target.Parent;
            value = target.Parent is AssignmentExpressionSyntax assignment && assignment.Left == target ? assignment.Right : null;
            return value is not null
                || target.Parent is ArgumentSyntax { RefKindKeyword.RawKind: not 0 }
                || target.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax { Parent: AssignmentExpressionSyntax deconstruction } tuple }
                    && deconstruction.Left == tuple;
        }

        private Origin Read(ExpressionSyntax value) => Of(ModelOf(value)?.GetOperation(value));

        private SemanticModel? ModelOf(SyntaxNode node) => compilation.ModelOf(node.SyntaxTree);
    }
}
