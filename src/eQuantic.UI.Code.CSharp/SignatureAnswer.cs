using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// The signatures of the call a caret is in. Roslyn has them for Visual Studio alone, so they are read here: the list of arguments
/// from the syntax, and what it can call from the semantic model.
/// </summary>
internal sealed class SignatureAnswer
{
    private static readonly SymbolDisplayFormat Called = SymbolDisplayFormat.MinimallyQualifiedFormat
        .WithMemberOptions(SymbolDisplayMemberOptions.IncludeType | SymbolDisplayMemberOptions.IncludeContainingType | SymbolDisplayMemberOptions.IncludeRef)
        .WithParameterOptions(SymbolDisplayParameterOptions.None).WithKindOptions(SymbolDisplayKindOptions.None);

    private static readonly SymbolDisplayFormat Parameter = SymbolDisplayFormat.MinimallyQualifiedFormat.WithParameterOptions(
        SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeName | SymbolDisplayParameterOptions.IncludeModifiers
        | SymbolDisplayParameterOptions.IncludeDefaultValue);

    private readonly SemanticModel _model;
    /// <summary>What the list is given to: the call, the index, the attribute, or the name its type arguments are of.</summary>
    private readonly SyntaxNode _called;
    /// <summary>Where the code is asked what it can reach: at the caret, or at the list when the caret is past what is written.</summary>
    private readonly int _at;
    private readonly WrittenArguments _written;

    private SignatureAnswer(SemanticModel model, SyntaxNode called, int at, WrittenArguments written) =>
        (_model, _called, _at, _written) = (model, called, called.FullSpan.Contains(at) ? at : called.GetFirstToken().SpanStart, written);

    public static async Task<CodeSignatureHelp?> OfAsync(Document read, int at, CancellationToken cancellation)
    {
        var root = await read.GetSyntaxRootAsync(cancellation).ConfigureAwait(false);
        if (IsIndexAt(root!, at))
        {
            // With a word in it, it is read as one, and what is on the line after is no longer the name of what it declares.
            read = read.WithText((await read.GetTextAsync(cancellation).ConfigureAwait(false)).WithChanges(new TextChange(new(at, 0), "default")));
            root = await read.GetSyntaxRootAsync(cancellation).ConfigureAwait(false);
        }
        var lists = ListsAt(root!, at).ToList();
        if (lists.Count == 0) return null;
        var model = await read.GetSemanticModelAsync(cancellation).ConfigureAwait(false);
        // An array's index, a nameof and a name nobody declared can call nothing, and are an argument of the call around them.
        return lists.Select(list => new SignatureAnswer(model!, list.Called, at, list.Written).Help()).FirstOrDefault(help => help is not null);
    }

    /// <summary>Whether <paramref name="at"/> is in an index with nothing in it yet, where a statement starts: the type of an array to
    /// C#, which would declare what comes after it. One that has its name on its own line does.</summary>
    private static bool IsIndexAt(SyntaxNode root, int at) =>
        root.FindToken(at) is var token && (token.SpanStart < at ? token : token.GetPreviousToken()).Parent is ArrayRankSpecifierSyntax
        {
            Parent: ArrayTypeSyntax { ElementType: NameSyntax or NullableTypeSyntax, Parent: VariableDeclarationSyntax { Parent: not BaseFieldDeclarationSyntax } declaration } type,
        } list
        && type.RankSpecifiers[0] == list && at >= list.OpenBracketToken.Span.End && at <= list.CloseBracketToken.SpanStart
        && (declaration.Variables[0].Identifier is { IsMissing: true } || type.GetTrailingTrivia().Any(SyntaxKind.EndOfLineTrivia));

    /// <summary>The lists of arguments <paramref name="at"/> is in, the innermost first. The statements of a lambda are a place of their
    /// own, where the call the lambda is given to is no longer what is being written.</summary>
    private static IEnumerable<(SyntaxNode Called, WrittenArguments Written)> ListsAt(SyntaxNode root, int at)
    {
        foreach (var name in NamesAt(root, at)) yield return name;
        var token = root.FindToken(at);
        if (token.SpanStart >= at) token = token.GetPreviousToken();
        for (var node = token.Parent; node is not (null or BlockSyntax or MemberDeclarationSyntax); node = node.Parent)
        {
            var (open, close) = node switch
            {
                ArgumentListSyntax list => (list.OpenParenToken, list.CloseParenToken),
                BracketedArgumentListSyntax { Parent: not VariableDeclaratorSyntax } list => (list.OpenBracketToken, list.CloseBracketToken),
                AttributeArgumentListSyntax list => (list.OpenParenToken, list.CloseParenToken),
                TypeArgumentListSyntax list => (list.LessThanToken, list.GreaterThanToken),
                _ => default,
            };
            if (!open.IsKind(SyntaxKind.None) && at >= open.Span.End && (close.IsMissing || at <= close.SpanStart))
                yield return (node.Parent!, WrittenArguments.Of(node, at));
        }
    }

    /// <summary>The names whose type arguments <paramref name="at"/> is in, the innermost first. Without its <c>&gt;</c> C# reads a
    /// comparison, so they are read from the words before the caret: a name, a <c>&lt;</c>, and what a type is written with.</summary>
    private static IEnumerable<(SyntaxNode Called, WrittenArguments Written)> NamesAt(SyntaxNode root, int at)
    {
        // The last word that starts before the caret, a comma that C# skipped among them, which is written in the space of a token.
        var token = root.FindToken(at);
        while (token.SpanStart < at && !token.IsKind(SyntaxKind.None)) token = token.GetNextToken(includeZeroWidth: true);
        do token = Before(token);
        while (token.SpanStart >= at && !token.IsKind(SyntaxKind.None));
        // The brackets closed on the way back and not opened yet, and the commas outside of any.
        var (closed, commas) = (0, 0);
        for (; ; token = Before(token))
        {
            switch (token.Kind())
            {
                case SyntaxKind.GreaterThanToken or SyntaxKind.CloseParenToken or SyntaxKind.CloseBracketToken:
                    closed++;
                    break;
                case SyntaxKind.GreaterThanGreaterThanToken:
                    closed += 2;
                    break;
                case SyntaxKind.LessThanToken or SyntaxKind.OpenParenToken or SyntaxKind.OpenBracketToken when closed > 0:
                    closed--;
                    break;
                case SyntaxKind.LessThanToken when Before(token).Parent is SimpleNameSyntax name && name.Identifier == Before(token):
                    yield return (name, name is GenericNameSyntax { TypeArgumentList: var list } ? WrittenArguments.Of(list, at) : WrittenArguments.Unwritten(commas));
                    commas = 0;
                    break;
                case SyntaxKind.CommaToken:
                    if (closed == 0) commas++;
                    break;
                case SyntaxKind.IdentifierToken or SyntaxKind.DotToken or SyntaxKind.ColonColonToken or SyntaxKind.GlobalKeyword or SyntaxKind.QuestionToken
                    or SyntaxKind.AsteriskToken:
                case var kind when SyntaxFacts.IsPredefinedType(kind):
                    break;
                default:
                    yield break;
            }
        }

        static SyntaxToken Before(SyntaxToken token) => token.GetPreviousToken(includeSkipped: true);
    }

    private CodeSignatureHelp? Help()
    {
        // The ones that take the fewest first, as Visual Studio lists them.
        var called = Candidates().Distinct(SymbolEqualityComparer.Default).OfType<ISymbol>().OrderBy(each => ParametersOf(each).Length).ToList();
        if (_called is SimpleNameSyntax) return Generics(called);
        return called.Count == 0 ? null : new CodeSignatureHelp(called.ConvertAll(Said)) { ActiveSignature = Best(called) };
    }

    // ---- what the list can call -------------------------------------------------------------------------

    private IEnumerable<ISymbol> Candidates() => _called switch
    {
        InvocationExpressionSyntax call => Methods(call.Expression),
        ObjectCreationExpressionSyntax made => Made(_model.GetTypeInfo(made.Type).Type),
        ImplicitObjectCreationExpressionSyntax made => Made(TypeOf(made)),
        ConstructorInitializerSyntax { Parent: ConstructorDeclarationSyntax holder } chained when _model.GetDeclaredSymbol(holder) is { } itself =>
            chained.IsKind(SyntaxKind.BaseConstructorInitializer) ? Constructors(itself.ContainingType.BaseType)
            : Constructors(itself.ContainingType).Where(each => !SymbolEqualityComparer.Default.Equals(each, itself)),
        PrimaryConstructorBaseTypeSyntax based => Constructors(_model.GetTypeInfo(based.Type).Type),
        AttributeSyntax attribute => Made(_model.GetTypeInfo(attribute).Type),
        // What a base protects is reached through the word, and not through a value of the base.
        ElementAccessExpressionSyntax { Expression: BaseExpressionSyntax } => Indexers(_model.LookupBaseMembers(_at, WellKnownMemberNames.Indexer)),
        // The name of a type has none: it is an array of it that is being written.
        ElementAccessExpressionSyntax access => _model.GetSymbolInfo(access.Expression) is { Symbol: ITypeSymbol } or { CandidateReason: CandidateReason.NotAValue }
            ? [] : Indexers(TypeOf(access.Expression)),
        ElementBindingExpressionSyntax binding => Indexers(TypeOf(ReceiverOf(binding))),
        ImplicitElementAccessSyntax set => Indexers(TypeOf(InitializedBy(set))),
        SimpleNameSyntax name => Named(name),
        _ => [],
    };

    private IEnumerable<ISymbol> Methods(ExpressionSyntax called)
    {
        var group = _model.GetMemberGroup(called).OfType<IMethodSymbol>().ToList();
        // A value is called too.
        if (group.Count == 0 && _model.GetTypeInfo(called).Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke }) return [invoke];
        if (group.Count == 0 && _model.GetTypeInfo(called).Type is IFunctionPointerTypeSymbol { Signature: var signature }) return [signature];
        group.RemoveAll(each => !_model.IsAccessible(_at, each));
        if (called is SimpleNameSyntax)
        {
            // The instance is the one of the class the code is in, which has nothing of the class that one is written in.
            var instance = IsStatic(called) ? null : TypesAround().FirstOrDefault();
            return group.Where(each => each.IsStatic || each.MethodKind == MethodKind.LocalFunction || (instance is not null && IsOf(instance, each.ContainingType)));
        }
        if (called is MemberBindingExpressionSyntax) return group.Where(each => !each.IsStatic && IsReached(each, ReceiverOf(called)));
        if (called is not MemberAccessExpressionSyntax { Expression: var on }) return group;
        // A type has the static ones, and a value the others. A property named as its type is both.
        var holder = _model.GetSymbolInfo(on).Symbol;
        if (holder is INamespaceOrTypeSymbol) return group.Where(each => each.IsStatic);
        var isBoth = holder is not null && holder.Name == _model.GetTypeInfo(on).Type?.Name;
        return group.Where(each => each.IsStatic ? isBoth : IsReached(each, on));
    }

    /// <summary>Whether the code can call <paramref name="method"/> on <paramref name="on"/>: a class reaches what its base protects on
    /// a value of its own, and on no other of its base's.</summary>
    private bool IsReached(ISymbol method, ExpressionSyntax? on) => on is BaseExpressionSyntax || TypesAround().FirstOrDefault() is not { } within
        || _model.Compilation.IsSymbolAccessibleWithin(method, within, TypeOf(on));

    /// <summary>The types <see cref="_at"/> is in, the innermost first.</summary>
    private IEnumerable<INamedTypeSymbol> TypesAround()
    {
        for (var each = _model.GetEnclosingSymbol(_at); each is not null; each = each.ContainingSymbol)
        {
            if (each is INamedTypeSymbol type) yield return type;
        }
    }

    /// <summary>Whether <paramref name="type"/> is <paramref name="other"/> or has what it declares, from its bases and
    /// interfaces.</summary>
    private static bool IsOf(ITypeSymbol type, ITypeSymbol other)
    {
        // An interface's code has it too, and no base says so.
        if (other.SpecialType == SpecialType.System_Object) return true;
        for (var each = type; each is not null; each = each.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(each.OriginalDefinition, other.OriginalDefinition)) return true;
        }
        return type.AllInterfaces.Any(each => SymbolEqualityComparer.Default.Equals(each.OriginalDefinition, other.OriginalDefinition));
    }

    /// <summary>Whether <paramref name="place"/> has no instance: a static member or function, a statement of the file's own, a field's
    /// value, what a constructor hands to another, an attribute.</summary>
    private static bool IsStatic(SyntaxNode place)
    {
        foreach (var node in place.Ancestors())
        {
            switch (node)
            {
                case LocalFunctionStatementSyntax { Modifiers: var modifiers } when modifiers.Any(SyntaxKind.StaticKeyword):
                case AnonymousFunctionExpressionSyntax { Modifiers: var given } when given.Any(SyntaxKind.StaticKeyword):
                case ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax or AttributeSyntax:
                case EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax or VariableDeclaratorSyntax { Parent.Parent: BaseFieldDeclarationSyntax } }:
                    return true;
                case MemberDeclarationSyntax member:
                    return member is GlobalStatementSyntax || member.Modifiers.Any(SyntaxKind.StaticKeyword);
            }
        }
        return false;
    }

    private IEnumerable<ISymbol> Indexers(ITypeSymbol? type) => type is null ? [] : Indexers(_model.LookupSymbols(_at, type, WellKnownMemberNames.Indexer));

    private static IEnumerable<ISymbol> Indexers(ImmutableArray<ISymbol> all)
    {
        var found = all.OfType<IPropertySymbol>().Where(each => each.IsIndexer).ToList();
        return found.Where(each => !found.Exists(other => Hides(other, each)));
    }

    /// <summary>Whether <paramref name="indexer"/> overrides or hides <paramref name="other"/>, one its type has from a base.</summary>
    private static bool Hides(IPropertySymbol indexer, IPropertySymbol other) =>
        !SymbolEqualityComparer.Default.Equals(indexer.ContainingType, other.ContainingType) && IsOf(indexer.ContainingType, other.ContainingType)
        && indexer.Parameters.Length == other.Parameters.Length && indexer.Parameters.Zip(other.Parameters).All(each =>
            each.First.RefKind == each.Second.RefKind && SymbolEqualityComparer.Default.Equals(each.First.Type, each.Second.Type));

    /// <summary>What <paramref name="binding"/> is asked of, in <c>a?.B</c> and <c>a?[0]</c>. In <c>a?[0]?.B</c> the index is itself what
    /// the second is asked of, and is asked of <c>a</c>.</summary>
    private static ExpressionSyntax? ReceiverOf(ExpressionSyntax binding) =>
        binding.Ancestors().OfType<ConditionalAccessExpressionSyntax>().FirstOrDefault(each => each.WhenNotNull.Span.Contains(binding.Span))?.Expression;

    /// <summary>What the initializer that sets <paramref name="set"/> is of: what is being made, or the member it is given to.</summary>
    private static ExpressionSyntax? InitializedBy(ImplicitElementAccessSyntax set) => set.FirstAncestorOrSelf<InitializerExpressionSyntax>()?.Parent switch
    {
        AssignmentExpressionSyntax { Left: var member } => member,
        var made => made as BaseObjectCreationExpressionSyntax,
    };

    /// <summary>The type of <paramref name="on"/>, and of a nullable value the one it has when it has one. What <c>new</c> makes is of
    /// the type it names, or of the one it is given to.</summary>
    private ITypeSymbol? TypeOf(ExpressionSyntax? on) => (on switch
    {
        null => null,
        ObjectCreationExpressionSyntax made => _model.GetTypeInfo(made.Type).Type,
        ImplicitObjectCreationExpressionSyntax made => _model.GetTypeInfo(made) is var type ? type.Type ?? type.ConvertedType : null,
        _ => _model.GetTypeInfo(on).Type,
    }) switch
    {
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] } => value,
        var type => type,
    };

    /// <summary>The constructors <c>new</c> can call. A protected one is a derived class's to hand arguments to and not to make one
    /// with, unless the code is the class's own.</summary>
    private IEnumerable<IMethodSymbol> Made(ITypeSymbol? type) => Constructors(type).Where(each => each.DeclaredAccessibility switch
    {
        Accessibility.Protected or Accessibility.ProtectedAndInternal => IsOfItsOwn(each.ContainingType),
        Accessibility.ProtectedOrInternal => SymbolEqualityComparer.Default.Equals(each.ContainingAssembly, _model.Compilation.Assembly) || IsOfItsOwn(each.ContainingType),
        _ => true,
    });

    private bool IsOfItsOwn(INamedTypeSymbol type) =>
        TypesAround().Any(each => SymbolEqualityComparer.Default.Equals(each.OriginalDefinition, type.OriginalDefinition));

    private IEnumerable<IMethodSymbol> Constructors(ITypeSymbol? type) => type is INamedTypeSymbol { TypeKind: not TypeKind.Delegate } named
        ? named.InstanceConstructors.Where(each => _model.IsAccessible(_at, each)) : [];

    private IEnumerable<ISymbol> Named(SimpleNameSyntax generic)
    {
        // A value that a `<` compares, though a method of its name may take type arguments, as a list's Count.
        if (generic is IdentifierNameSyntax && _model.GetSymbolInfo(generic).Symbol is not (null or IMethodSymbol or INamespaceOrTypeSymbol)) return [];
        var left = generic.Parent switch
        {
            QualifiedNameSyntax qualified when qualified.Right == generic => qualified.Left,
            MemberAccessExpressionSyntax access when access.Name == generic => access.Expression,
            MemberBindingExpressionSyntax binding => ReceiverOf(binding),
            _ => (ExpressionSyntax?)null,
        };
        var holder = left is null ? null : _model.GetSymbolInfo(left).Symbol as INamespaceOrTypeSymbol ?? TypeOf(left);
        IEnumerable<ISymbol> Of(string name) => _model.LookupSymbols(generic.SpanStart, holder, name, includeReducedExtensionMethods: true)
            .Where(each => each is INamedTypeSymbol { Arity: > 0 } or IMethodSymbol { Arity: > 0 });
        var named = Of(generic.Identifier.ValueText);
        if (!IsAttributes(generic)) return named;
        // An attribute is written without the ending of its name.
        var attribute = _model.Compilation.GetTypeByMetadataName("System.Attribute");
        return named.Concat(Of(generic.Identifier.ValueText + "Attribute")).Where(each => each is INamedTypeSymbol type && attribute is not null && IsOf(type, attribute));
    }

    /// <summary>Whether <paramref name="name"/> names an attribute, and not what holds it.</summary>
    private static bool IsAttributes(SimpleNameSyntax name) =>
        name.Parent is AttributeSyntax or AliasQualifiedNameSyntax { Parent: AttributeSyntax }
        || name.Parent is QualifiedNameSyntax { Parent: AttributeSyntax } whole && whole.Right == name;

    private static ImmutableArray<IParameterSymbol> ParametersOf(ISymbol symbol) => symbol switch
    {
        IMethodSymbol method => method.Parameters,
        IPropertySymbol indexer => indexer.Parameters,
        _ => [],
    };

    // ---- the one that applies ---------------------------------------------------------------------------

    /// <summary>The one the call binds to, or, while it is not whole, the first that takes what is written so far.</summary>
    private int Best(List<ISymbol> called)
    {
        var bound = _model.GetSymbolInfo(_called).Symbol;
        var best = bound is null ? -1 : called.FindIndex(each => IsSame(each, bound));
        if (best < 0) best = called.FindIndex(each => HasRoom(each) && Takes(each));
        if (best < 0) best = called.FindIndex(HasRoom);
        return Math.Max(0, best);
    }

    private static bool IsSame(ISymbol one, ISymbol other)
    {
        static ISymbol Written(ISymbol symbol) => (symbol is IMethodSymbol { ReducedFrom: { } from } ? from : symbol).OriginalDefinition;
        return SymbolEqualityComparer.Default.Equals(Written(one), Written(other));
    }

    /// <summary>Whether <paramref name="called"/> has a parameter for the argument the caret is on.</summary>
    private bool HasRoom(ISymbol called) => _written.Values.Count == 0 || _written.ParameterOf(_written.Current, ParametersOf(called)) >= 0;

    private bool Takes(ISymbol called)
    {
        var parameters = ParametersOf(called);
        for (var i = 0; i < _written.Values.Count; i++)
        {
            var (_, value, handed) = _written.Values[i];
            if (value.IsMissing) continue;
            if (_written.ParameterOf(i, parameters) is not (>= 0 and var index)) return false;
            var parameter = parameters[index];
            if (!IsTaken(handed, parameter.RefKind)) return false;
            if (handed is SyntaxKind.OutKeyword) continue;
            // What is handed as it stands is of the parameter's own type.
            if (handed is not SyntaxKind.None && !IsOpen(parameter.Type) && !_model.ClassifyConversion(value, parameter.Type).IsIdentity) return false;
            if (handed is SyntaxKind.None && !Converts(value, parameter.Type) && !(parameter.IsParams && Converts(value, ElementOf(parameter.Type)))) return false;
        }
        return true;
    }

    /// <summary>Whether a parameter of <paramref name="kind"/> takes an argument written with <paramref name="handed"/>.</summary>
    private static bool IsTaken(SyntaxKind handed, RefKind kind) => kind switch
    {
        RefKind.Ref => handed is SyntaxKind.RefKeyword,
        RefKind.Out => handed is SyntaxKind.OutKeyword,
        RefKind.In or RefKind.RefReadOnlyParameter => handed is not SyntaxKind.OutKeyword,
        _ => handed is SyntaxKind.None,
    };

    private bool Converts(ExpressionSyntax value, ITypeSymbol type) => IsOpen(type) || _model.ClassifyConversion(value, type).IsImplicit;

    /// <summary>Whether <paramref name="type"/> is, or is of, a type the call has not settled yet.</summary>
    private static bool IsOpen(ITypeSymbol type) => type switch
    {
        ITypeParameterSymbol => true,
        IArrayTypeSymbol array => IsOpen(array.ElementType),
        INamedTypeSymbol named => named.TypeArguments.Any(IsOpen),
        _ => false,
    };

    private static ITypeSymbol ElementOf(ITypeSymbol list) => list switch
    {
        IArrayTypeSymbol array => array.ElementType,
        INamedTypeSymbol { TypeArguments: [var element] } => element,
        _ => list,
    };

    // ---- how each is said -------------------------------------------------------------------------------

    private CodeSignature Said(ISymbol called)
    {
        var name = called switch
        {
            IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => Short(constructor.ContainingType, Called),
            IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } invoke => $"{Short(invoke.ReturnType, Called)} {Short(invoke.ContainingType, Called)}",
            IMethodSymbol { MethodKind: MethodKind.FunctionPointerSignature } pointer => $"{Short(pointer.ReturnType, Called)} delegate*",
            _ => Short(called, Called),
        };
        var words = new SymbolWords(called, _model);
        var parameters = ParametersOf(called);
        var (open, close) = called is IPropertySymbol ? ('[', ']') : ('(', ')');
        return Written(name, open, close, parameters.Select(each => (Short(each, Parameter), words.Of("param", each.Name)))) with
        {
            Documentation = words.Summary,
            ActiveParameter = _written.ParameterOf(_written.Current, parameters),
        };
    }

    /// <summary>A type or a method of which the type arguments are being written. Overloads that take the same ones are said once.</summary>
    private CodeSignatureHelp? Generics(List<ISymbol> named)
    {
        var said = new List<CodeSignature>();
        var active = -1;
        foreach (var each in named.OrderBy(each => TypeParametersOf(each).Length))
        {
            var words = new SymbolWords(each, _model);
            var parameters = TypeParametersOf(each);
            var signature = Written(each.Name, '<', '>', parameters.Select(parameter => (parameter.Name, words.Of("typeparam", parameter.Name)))) with
            {
                Documentation = words.Summary,
                ActiveParameter = _written.Current,
            };
            if (said.Exists(other => other.Label == signature.Label)) continue;
            if (active < 0 && _written.Values.Count <= parameters.Length) active = said.Count;
            said.Add(signature);
        }
        return said.Count == 0 ? null : new CodeSignatureHelp(said) { ActiveSignature = Math.Max(0, active) };
    }

    private static ImmutableArray<ITypeParameterSymbol> TypeParametersOf(ISymbol symbol) => symbol switch
    {
        IMethodSymbol method => method.TypeParameters,
        INamedTypeSymbol type => type.TypeParameters,
        _ => [],
    };

    private static CodeSignature Written(string name, char open, char close, IEnumerable<(string Label, string? Words)> parameters)
    {
        var label = new StringBuilder(name).Append(open);
        var said = new List<CodeSignatureParameter>();
        foreach (var (parameter, words) in parameters)
        {
            if (said.Count > 0) label.Append(", ");
            said.Add(new CodeSignatureParameter(parameter) { Documentation = words, Start = label.Length });
            label.Append(parameter);
        }
        return new CodeSignature(label.Append(close).ToString()) { Parameters = said };
    }

    private string Short(ISymbol symbol, SymbolDisplayFormat format) => symbol.ToMinimalDisplayString(_model, _at, format);
}
