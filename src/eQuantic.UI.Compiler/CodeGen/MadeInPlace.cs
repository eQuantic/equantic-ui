using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Whether each object of a class that an expression gives is made where the expression is written (#2922):
/// <c>new Order { Id = 3 }</c>, <c>rows.Select(row => new Line(row.Name)).ToList()</c>. Its construction is then all that
/// ever worked on it, whatever the methods of its class would do, and the source says which class it is of.
/// </summary>
internal sealed class MadeInPlace(Compilation compilation)
{
    /// <summary>The types whose construction is being read: one that makes another of itself says nothing new.</summary>
    private readonly HashSet<ISymbol> _reading = new(SymbolEqualityComparer.Default);

    /// <summary>Whether <paramref name="work"/> gives such objects of <paramref name="owner"/>: an assignment, or a call that
    /// puts them in a collection of .NET's. A method of the app's may do more with what it takes.</summary>
    public bool IsGivenBy(HeldWork work, INamedTypeSymbol owner) => work switch
    {
        {
            At: AssignmentExpressionSyntax
            {
                RawKind: (int)SyntaxKind.SimpleAssignmentExpression or (int)SyntaxKind.CoalesceAssignmentExpression,
                Left: not TupleExpressionSyntax,
            } given,
        } => IsGivenIn(given, owner),
        { Called: null, Reached: not IMethodSymbol, At: InvocationExpressionSyntax call } =>
            call.ArgumentList.Arguments.All(argument => Is(argument.Expression, owner)),
        _ => false,
    };

    /// <summary>Whether what an assignment gives is made in it: its value, and the key a dictionary keeps it under
    /// (<c>_areas[new Circle(2)] = 4</c>, and <c>{ [new Circle(2)] = 4 }</c> of an initializer).</summary>
    private bool IsGivenIn(AssignmentExpressionSyntax given, INamedTypeSymbol owner) => Is(given.Right, owner) && given.Left switch
    {
        ElementAccessExpressionSyntax { ArgumentList: var keys } => keys.Arguments.All(key => Is(key.Expression, owner)),
        ImplicitElementAccessSyntax { ArgumentList: var keys } => keys.Arguments.All(key => Is(key.Expression, owner)),
        _ => true,
    };

    /// <summary>Whether each answer of a method, or of a function, is made where it answers.</summary>
    public bool IsAnsweredBy(SyntaxNode code, INamedTypeSymbol owner) =>
        AnswersOf(code) is { Count: > 0 } answers && answers.All(answer => Is(answer, owner));

    /// <summary>Whether each object of <paramref name="owner"/> that <paramref name="given"/> gives is made in it.</summary>
    public bool Is(ExpressionSyntax given, INamedTypeSymbol owner)
    {
        if (compilation.ModelOf(given.SyntaxTree) is not { } model) return false;
        switch (given)
        {
            case LiteralExpressionSyntax or DefaultExpressionSyntax or ThrowExpressionSyntax:
                return true;
            case ParenthesizedExpressionSyntax inner:
                return Is(inner.Expression, owner);
            case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure:
                return Is(sure.Operand, owner);
            case CastExpressionSyntax cast:
                return Is(cast.Expression, owner);
            case ConditionalExpressionSyntax choice:
                return Is(choice.WhenTrue, owner) && Is(choice.WhenFalse, owner);
            case SwitchExpressionSyntax choice:
                return choice.Arms.All(arm => Is(arm.Expression, owner));
            case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } or:
                return Is(or.Left, owner) && Is(or.Right, owner);
            // A class of the app's is constructed and filled, as `new` does both, unless a method of the app's makes it.
            case CollectionExpressionSyntax list when Constructed(list, model) is { } filled:
                return !MayHold(filled, owner) || AreItems(list) && IsLeftAsMade(filled, owner);
            case CollectionExpressionSyntax list:
                return CollectionOfAType.Called(list, model).Any() ? !MayHold(model.GetTypeInfo(list).ConvertedType!, owner) : AreItems(list);
            case ArrayCreationExpressionSyntax { Initializer: { } items }:
                return Is(items, owner);
            case ImplicitArrayCreationExpressionSyntax { Initializer: var items }:
                return Is(items, owner);
            case InitializerExpressionSyntax items:
                return items.Expressions.All(item => item is AssignmentExpressionSyntax set ? IsGivenIn(set, owner) : Is(item, owner));
            case BaseObjectCreationExpressionSyntax made:
                return IsMade(made, owner, model);
            case QueryExpressionSyntax { Body: { SelectOrGroup: SelectClauseSyntax select, Continuation: null } }:
                return Is(select.Expression, owner);
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } call
                when model.GetSymbolInfo(call).Symbol is IMethodSymbol { ContainingType: { } declaring } && BoundaryShape.IsPlatform(declaring):
                if (access.Name.Identifier.ValueText is "ToList" or "ToArray" or "ToHashSet" or "AsEnumerable") return Is(access.Expression, owner);
                if (access.Name.Identifier.ValueText == "Select" && call.ArgumentList.Arguments is [{ Expression: LambdaExpressionSyntax each }])
                    return IsAnsweredBy(each, owner);
                if (access.Name.Identifier.ValueText == nameof(Task.FromResult)) return call.ArgumentList.Arguments.All(argument => Is(argument.Expression, owner));
                break;
        }

        return model.GetTypeInfo(given).Type is not { } type || !MayHold(type, owner);

        bool AreItems(CollectionExpressionSyntax list) => list.Elements.All(element => element switch
        {
            ExpressionElementSyntax item => Is(item.Expression, owner),
            SpreadElementSyntax items => Is(items.Expression, owner),
            WithElementSyntax { ArgumentList.Arguments: var arguments } => arguments.All(argument => Is(argument.Expression, owner)),
            _ => false,
        });
    }

    private bool IsMade(BaseObjectCreationExpressionSyntax made, INamedTypeSymbol owner, SemanticModel model)
    {
        if (model.GetTypeInfo(made).Type is not INamedTypeSymbol type) return false;
        if (!MayHold(type, owner)) return true;
        if (made.ArgumentList is { } arguments && !arguments.Arguments.All(argument => Is(argument.Expression, owner))) return false;
        if (made.Initializer is { } initializer && !Is(initializer, owner)) return false;
        // What an initializer gives a member no wire carries, a delegate's among them, is not what its construction gives it in
        // the browser.
        if (!SymbolEqualityComparer.Default.Equals(type, owner)) return IsLeftAsMade(type, owner);
        return made.Initializer is null || made.Initializer.Expressions.OfType<AssignmentExpressionSyntax>()
                .All(set => model.GetSymbolInfo(set.Left).Symbol is { } member && WireMember.IsWritten(member) && member.TypeHeld()?.TypeKind != TypeKind.Delegate);
    }

    /// <summary>The class of the app's whose constructor a collection expression calls, or null.</summary>
    private static INamedTypeSymbol? Constructed(CollectionExpressionSyntax list, SemanticModel model) =>
        CollectionOfAType.Called(list, model).FirstOrDefault() is IMethodSymbol { MethodKind: MethodKind.Constructor, ContainingType: var type } ? type : null;

    /// <summary>Whether what was constructed as a <paramref name="type"/> holds what it was given, and nothing its construction got elsewhere.</summary>
    private bool IsLeftAsMade(INamedTypeSymbol type, INamedTypeSymbol owner) => SymbolEqualityComparer.Default.Equals(type, owner)
        || !IsOne(type, owner) && (BoundaryShape.IsPlatform(type) || MakesItsOwn(type, owner));

    /// <summary>Whether what the construction of another class gives its members is made there too, or is what it was given.</summary>
    private bool MakesItsOwn(INamedTypeSymbol type, INamedTypeSymbol owner)
    {
        if (!_reading.Add(type)) return true;
        try
        {
            return !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, owner.OriginalDefinition)
                && OwnState.ChainOf(type).ToList() is { Count: > 0 } chain
                && chain.SelectMany(at => at.ReadDeclarations()).All(reference => reference.GetSyntax() is TypeDeclarationSyntax declaration
                    && declaration.Members.All(member => MakesItsOwn(member, owner)));
        }
        finally
        {
            _reading.Remove(type);
        }
    }

    private bool MakesItsOwn(MemberDeclarationSyntax member, INamedTypeSymbol owner) => member switch
    {
        FieldDeclarationSyntax fields => fields.Declaration.Variables.All(variable => variable.Initializer is not { Value: var start } || IsGivenOrMade(start, owner)),
        PropertyDeclarationSyntax { Initializer.Value: { } start } => IsGivenOrMade(start, owner),
        ConstructorDeclarationSyntax { ExpressionBody.Expression: var only } => IsAStart(only, owner),
        ConstructorDeclarationSyntax { Body.Statements: var statements } =>
            statements.All(statement => statement is ExpressionStatementSyntax { Expression: var one } && IsAStart(one, owner)),
        _ => true,
    };

    private bool IsAStart(ExpressionSyntax statement, INamedTypeSymbol owner) => statement is AssignmentExpressionSyntax
    {
        RawKind: (int)SyntaxKind.SimpleAssignmentExpression,
        Right: var start,
    } && IsGivenOrMade(start, owner);

    private bool IsGivenOrMade(ExpressionSyntax start, INamedTypeSymbol owner) =>
        compilation.ModelOf(start.SyntaxTree)?.GetSymbolInfo(start).Symbol is IParameterSymbol || Is(start, owner);

    /// <summary>Whether a value of <paramref name="type"/> may be, or hold where the wire shows it, one of <paramref name="owner"/>.</summary>
    private static bool MayHold(ITypeSymbol type, INamedTypeSymbol owner) => type.TypeKind is TypeKind.TypeParameter or TypeKind.Dynamic
        || OwnState.ReachedBy(type).Any(at => at.SpecialType == SpecialType.System_Object || IsOne(at, owner) || IsOne(owner, at));

    private static bool IsOne(INamedTypeSymbol type, INamedTypeSymbol of)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, of.OriginalDefinition)) return true;
        return type.AllInterfaces.Any(face => SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, of.OriginalDefinition));
    }

    /// <summary>What a method, or a function, answers with, each place it does.</summary>
    public static IReadOnlyList<ExpressionSyntax> AnswersOf(SyntaxNode code) => code switch
    {
        LambdaExpressionSyntax { ExpressionBody: { } answer } => [answer],
        BaseMethodDeclarationSyntax { ExpressionBody.Expression: { } answer } => [answer],
        _ => code.DescendantNodes(node => node == code || node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
            .OfType<ReturnStatementSyntax>().Select(answer => answer.Expression).OfType<ExpressionSyntax>().ToList(),
    };
}
