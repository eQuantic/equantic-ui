using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace eQuantic.UI.Design;

/// <summary>
/// What C# says of one document, read among the sources, where a library of the app is what its author sees (#3308).
/// <para>
/// A library's source generators run in its build. What one writes is in the library's assembly and in no file, so the sources say an
/// error at each use of it, and can tell the type of nothing that comes of it. Wherever they cannot tell, the assemblies the build
/// referenced are asked. Where they can, the sources are right: an assembly is what a library was at its last build.
/// </para>
/// </summary>
internal sealed class DocumentDiagnostics
{
    private readonly SyntaxTree _tree;
    private readonly HandedSources _app;
    private readonly ReferencedProject? _project;
    private readonly SemanticModel _sources;
    private readonly Lazy<SemanticModel> _built;

    private DocumentDiagnostics(SyntaxTree tree, HandedSources app, IEnumerable<MetadataReference> assemblies)
    {
        _tree = tree;
        _app = app;
        _project = app.ProjectThatHolds(tree.FilePath);
        _sources = app.With(tree).GetSemanticModel(tree);
        _built = new Lazy<SemanticModel>(() => (_project is null ? app.OverAssemblies(app.With(tree), assemblies) : app.Alone(tree, assemblies)).GetSemanticModel(tree));
    }

    /// <summary>What C# says of <paramref name="tree"/> in <paramref name="app"/>, whose build compiled it over
    /// <paramref name="assemblies"/>, in the order of the document.</summary>
    public static IReadOnlyList<Diagnostic> Of(SyntaxTree tree, HandedSources app, IEnumerable<MetadataReference> assemblies) =>
        new DocumentDiagnostics(tree, app, assemblies).Said();

    private IReadOnlyList<Diagnostic> Said()
    {
        // A pack's types stand in its source and in its assembly, and that is not the app's to mend.
        var said = _sources.GetDiagnostics().Where(diagnostic => diagnostic.Id != "CS0436" || !IsOfAPack(diagnostic)).ToList();
        var errors = said.Where(IsAnError).ToList();
        if (_app.Projects.Count == 0 || errors.Count == 0 && _app.Generated.IsEmpty) return said;

        var built = _built.Value;
        var overTheAssemblies = built.GetDiagnostics().Where(IsAnError).ToList();
        var places = overTheAssemblies.Select(PlaceOf).ToHashSet();
        var statements = errors.Select(error => StatementOf(At(error))).ToHashSet();
        // An error the libraries did not cause as they were when the app was opened is of what was changed in one since.
        var before = _app.AsOpened(_tree)?.GetSemanticModel(_tree).GetDiagnostics().Where(IsAnError).Select(PlaceOf).ToHashSet();

        var kept = errors.Where(error => before?.Contains(PlaceOf(error)) == false
            || !MayBeWritten(error, _app.Generated.Complete) && (places.Contains(PlaceOf(error)) || IsSure(error))).ToList();
        var known = kept.Select(PlaceOf).ToHashSet();
        // A type the document declares hides the one of its library's assembly, and what a generator wrote of it.
        var asked = overTheAssemblies.Where(error => StatementOf(At(error)) is var statement && (statements.Contains(statement) || IsUnsure(statement))
            && !(Means(_sources, At(error)) && !Means(built, At(error))) && !IsOfAnotherBuild(statement)
            && !known.Contains(PlaceOf(error)) && (_project is null || !MayBeWritten(error, type => IsHere(type) && _app.Generated.Complete(type))));
        return said.Where(diagnostic => !IsAnError(diagnostic)).Concat(kept).Concat(asked).OrderBy(diagnostic => diagnostic.Location.SourceSpan.Start).ToList();
    }

    private static bool IsAnError(Diagnostic diagnostic) => diagnostic.Severity == DiagnosticSeverity.Error;

    private SyntaxNode At(Diagnostic diagnostic) => _tree.GetRoot().FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

    private bool IsOfAPack(Diagnostic diagnostic) => _sources.GetSymbolInfo(At(diagnostic)).Symbol is { } type
        && type.DeclaringSyntaxReferences.Any(declaration => _app.PackFiles.Contains(declaration.SyntaxTree.FilePath));

    /// <summary>The whole chain of names an error is in: of a.b.c() one reading may miss the b and another the c.</summary>
    private TextSpan PlaceOf(Diagnostic diagnostic)
    {
        var at = At(diagnostic);
        while (at.Parent is MemberAccessExpressionSyntax or QualifiedNameSyntax or InvocationExpressionSyntax or ConditionalAccessExpressionSyntax or MemberBindingExpressionSyntax)
            at = at.Parent;
        return at.Span;
    }

    /// <summary>What a mistake is made in: the statement, the value a member is given, or the member.</summary>
    private static SyntaxNode StatementOf(SyntaxNode at) => at.AncestorsAndSelf().First(node =>
        node is StatementSyntax and not BlockSyntax or ArrowExpressionClauseSyntax or EqualsValueClauseSyntax or MemberDeclarationSyntax or CompilationUnitSyntax);

    /// <summary>Whether the sources cannot tell what something in <paramref name="statement"/> is, or what its class extends.</summary>
    private bool IsUnsure(SyntaxNode statement) =>
        statement.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(expression => IsUnknown(_sources.GetTypeInfo(expression).Type))
        || IsInAnUnknown(statement);

    /// <summary>Whether <paramref name="at"/> is in a class the sources cannot tell what it extends.</summary>
    private bool IsInAnUnknown(SyntaxNode at) =>
        at.FirstAncestorOrSelf<BaseTypeDeclarationSyntax>() is { } declaration && IsUnknown(_sources.GetDeclaredSymbol(declaration) as ITypeSymbol);

    /// <summary>Whether nothing the sources cannot tell may be why they say <paramref name="error"/>. C# misses a name only where it knows what was
    /// asked for one.</summary>
    private bool IsSure(Diagnostic error) => !(NameAt(At(error)) is { RawKind: not 0 } && !Means(_sources, At(error)) ? IsInAnUnknown(At(error)) : IsUnsure(StatementOf(At(error))));

    private static bool IsUnknown(ITypeSymbol? type)
    {
        for (var each = type; each is not null; each = each.BaseType)
            if (HoldsAnUnknown(each) || each.Interfaces.Any(HoldsAnUnknown)) return true;
        return false;

        // Of what is written of a type, which ends, and never of what each of those is.
        static bool HoldsAnUnknown(ITypeSymbol type) => type.TypeKind == TypeKind.Error
            || type is IArrayTypeSymbol array && HoldsAnUnknown(array.ElementType)
            || type is INamedTypeSymbol named && named.TypeArguments.Any(HoldsAnUnknown);
    }

    private static bool Means(SemanticModel model, SyntaxNode at) => at is ExpressionSyntax && model.GetSymbolInfo(at).Symbol is not null;

    private static SyntaxToken NameAt(SyntaxNode at) => at switch
    {
        SimpleNameSyntax simple => simple.Identifier,
        MemberAccessExpressionSyntax member => member.Name.Identifier,
        MemberBindingExpressionSyntax member => member.Name.Identifier,
        QualifiedNameSyntax qualified => qualified.Right.Identifier,
        AliasQualifiedNameSyntax aliased => aliased.Name.Identifier,
        MethodDeclarationSyntax method => method.Identifier,
        PropertyDeclarationSyntax property => property.Identifier,
        _ => default,
    };

    /// <summary>Whether a source generator writes what <paramref name="at"/> names, <paramref name="name"/>, where C# looks for it, or anywhere at all where the sources
    /// cannot tell where that is.</summary>
    private bool IsWritten(string name, SyntaxNode at)
    {
        if (at.Parent is AttributeSyntax || at.Parent?.Parent is AttributeSyntax && at.Parent is NameSyntax) return IsOneOf(name) || IsOneOf(name + "Attribute");
        return IsOneOf(name);

        bool IsOneOf(string name)
        {
            var after = After(at);
            if (LookedForIn(at, after) is not { } holders) return _app.Generated.Hold(name);
            return after is not null && _app.Generated.HoldAnExtension(name) || holders.Any(holder => _app.Generated.Hold(name, holder)
                || holder is ITypeSymbol type && GeneratedNames.Every(type).SelectMany(_app.Generated.BasesOf).Any(extended => HasOne(extended, name)));
        }

        // What a generator writes that a type extends may be of any assembly.
        bool HasOne(string extended, string name) => _built.Value.Compilation.GetTypeByMetadataName(extended) is not { } type
            || GeneratedNames.Every(type).Any(each => !each.GetMembers(name).IsEmpty);
    }

    /// <summary>What a name is written after: the a of a.b, of a?.b, of a::b and of new a { b = 1 }.</summary>
    private static SyntaxNode? After(SyntaxNode at) => at switch
    {
        MemberAccessExpressionSyntax member => member.Expression,
        QualifiedNameSyntax qualified => qualified.Left,
        AliasQualifiedNameSyntax aliased => aliased.Alias,
        MemberBindingExpressionSyntax => at.Ancestors().OfType<ConditionalAccessExpressionSyntax>().FirstOrDefault(access => access.WhenNotNull.Span.Contains(at.Span))?.Expression,
        _ => at.Parent switch
        {
            MemberAccessExpressionSyntax member when member.Name == at => After(member),
            QualifiedNameSyntax qualified when qualified.Right == at => After(qualified),
            AliasQualifiedNameSyntax aliased when aliased.Name == at => After(aliased),
            MemberBindingExpressionSyntax binding => After(binding),
            AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax initializer } given when given.Left == at => initializer.Parent,
            NameColonSyntax { Parent: SubpatternSyntax { Parent.Parent: RecursivePatternSyntax pattern } } => pattern,
            _ => null,
        },
    };

    /// <summary>Where C# looks for the name at <paramref name="at"/>: in what it is written <paramref name="after"/>, in the type that declares it, or in the types and
    /// the namespaces around it and those its file uses. Null where the sources cannot tell.</summary>
    private IReadOnlyList<INamespaceOrTypeSymbol>? LookedForIn(SyntaxNode at, SyntaxNode? after)
    {
        if (at is MemberDeclarationSyntax) return _sources.GetDeclaredSymbol(at)?.ContainingType is { } type ? [type] : null;
        // The base of a type may be what a generator writes of it.
        if (after is BaseExpressionSyntax) return at.FirstAncestorOrSelf<BaseTypeDeclarationSyntax>() is { } own && _sources.GetDeclaredSymbol(own) is INamedTypeSymbol extends ? [extends] : null;
        if (after is AssignmentExpressionSyntax given) after = given.Left;
        if (after is not null)
        {
            var info = _sources.GetTypeInfo(after);
            var value = after is PatternSyntax ? info.ConvertedType : info.Type ?? info.ConvertedType;
            if (value is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var held] }) value = held;
            if (value is not (null or IErrorTypeSymbol)) return [value];
            var named = after is IdentifierNameSyntax alias ? _sources.GetAliasInfo(alias)?.Target ?? _sources.GetSymbolInfo(after).Symbol : _sources.GetSymbolInfo(after).Symbol;
            return named is INamespaceOrTypeSymbol and not IErrorTypeSymbol ? [(INamespaceOrTypeSymbol)named] : null;
        }
        if (at.Parent is NameColonSyntax or NameEqualsSyntax || UsesAnUnknown()) return null;

        var around = new List<INamespaceOrTypeSymbol>();
        for (var holder = _sources.GetEnclosingSymbol(at.SpanStart); holder is not null; holder = holder.ContainingSymbol)
            if (holder is INamespaceOrTypeSymbol each) around.Add(each);
        foreach (var scope in _sources.GetImportScopes(at.SpanStart)) around.AddRange(scope.Imports.Select(import => import.NamespaceOrType));
        return around;
    }

    /// <summary>Whether the file uses a namespace or a type the sources cannot tell, by itself or by what its project puts in every file.</summary>
    private bool UsesAnUnknown() => _sources.Compilation.SyntaxTrees.Where(tree => tree == _tree || HandedSources.IsOfEveryFile(tree))
        .SelectMany(tree => tree.GetRoot().DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax).OfType<UsingDirectiveSyntax>())
        .Any(directive => directive.NamespaceOrType is NameSyntax name && (directive.SyntaxTree == _tree ? _sources : _sources.Compilation.GetSemanticModel(directive.SyntaxTree)).GetSymbolInfo(name).Symbol is null);

    /// <summary>Whether something <paramref name="statement"/> names is another in the sources than it was at the last build of its project, which the assemblies are of: a
    /// member with another signature, a type that extends or takes others, or a value of another type.</summary>
    private bool IsOfAnotherBuild(SyntaxNode statement) => statement.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(expression =>
    {
        // What comes of a generator's is known to the assemblies alone.
        foreach (var model in new[] { _sources, _built.Value })
        {
            var info = model.GetSymbolInfo(expression);
            if ((info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) is { ContainingType: { } holder } member && IsAnother(holder, member.Name)
                || model.GetTypeInfo(expression).Type is INamedTypeSymbol named && IsAnother(named, null)) return true;
        }
        return _sources.GetTypeInfo(expression).Type is { } type && !IsUnknown(type) && _built.Value.GetTypeInfo(expression).Type is { } was && !IsUnknown(was)
            && !(_sources.GetSymbolInfo(expression).Symbol?.ContainingType is { } owner && _app.Generated.Complete(owner)) && type.ToDisplayString(Whole) != was.ToDisplayString(Whole);
    });

    /// <summary>Whether a type of a library, <paramref name="asked"/> as either says it, has others named <paramref name="member"/> than it had, or, where none is named, extends or
    /// takes others. What a generator writes of one is in the assembly alone, and is no change.</summary>
    private bool IsAnother(INamedTypeSymbol asked, string? member)
    {
        var name = GeneratedNames.FullName(asked.OriginalDefinition);
        if (_sources.Compilation.GetTypeByMetadataName(name) is not { DeclaringSyntaxReferences.IsEmpty: false } now || IsHere(now)) return false;
        if (_built.Value.Compilation.GetTypeByMetadataName(name) is not { } was) return true;
        if (Said(now) is not { } said || Said(was) is not { } before) return false;
        return !said.IsSubsetOf(before) || !_app.Generated.Complete(now) && _app.Generated.BasesOf(now).Count == 0 && !before.IsSubsetOf(said);

        HashSet<string>? Said(INamedTypeSymbol type)
        {
            var every = member is null ? GeneratedNames.Every(type).ToList<ISymbol>()
                : type.GetMembers(member).Where(each => each.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal).ToList();
            return every.Any(NamesAnUnknown) ? null : every.Select(each => each.ToDisplayString(Whole)).ToHashSet(StringComparer.Ordinal);
        }
    }

    private static bool NamesAnUnknown(ISymbol member) => member switch
    {
        IMethodSymbol method => method.Parameters.Any(parameter => IsUnknown(parameter.Type)) || IsUnknown(method.ReturnType),
        IPropertySymbol property => property.Parameters.Any(parameter => IsUnknown(parameter.Type)) || IsUnknown(property.Type),
        IFieldSymbol field => IsUnknown(field.Type),
        IEventSymbol @event => IsUnknown(@event.Type),
        ITypeSymbol type => IsUnknown(type),
        _ => false,
    };

    /// <summary>All a caller may tell of a member, but whether a reference may be null, which stops no build.</summary>
    private static readonly SymbolDisplayFormat Whole = SymbolDisplayFormat.FullyQualifiedFormat
        .WithMemberOptions(SymbolDisplayMemberOptions.IncludeParameters | SymbolDisplayMemberOptions.IncludeType | SymbolDisplayMemberOptions.IncludeRef | SymbolDisplayMemberOptions.IncludeModifiers | SymbolDisplayMemberOptions.IncludeAccessibility)
        .WithParameterOptions(SymbolDisplayParameterOptions.IncludeType | SymbolDisplayParameterOptions.IncludeParamsRefOut | SymbolDisplayParameterOptions.IncludeName | SymbolDisplayParameterOptions.IncludeOptionalBrackets)
        .WithGenericsOptions(SymbolDisplayGenericsOptions.IncludeTypeParameters | SymbolDisplayGenericsOptions.IncludeTypeConstraints | SymbolDisplayGenericsOptions.IncludeVariance);

    private bool IsHere(ISymbol type) => type.DeclaringSyntaxReferences.Any(declaration => declaration.SyntaxTree == _tree);

    /// <summary>Whether an error may be that no file holds what a generator writes: a name, the body of a partial member, the members of a partial
    /// type, or, where every name is known, what a type is and converts to, of one that is <paramref name="completed"/>.</summary>
    private bool MayBeWritten(Diagnostic error, Func<INamedTypeSymbol, bool> completed)
    {
        var at = At(error);
        if (at is BaseTypeDeclarationSyntax declaration) return _sources.GetDeclaredSymbol(declaration) is INamedTypeSymbol type && _app.Generated.Complete(type);
        var name = NameAt(at);
        if (name.RawKind != 0 && !Means(_sources, at)) return IsWritten(name.ValueText, at);
        return StatementOf(at).DescendantNodesAndSelf().OfType<ExpressionSyntax>().Select(expression => _sources.GetTypeInfo(expression))
            .SelectMany(info => new[] { info.Type, info.ConvertedType }).OfType<INamedTypeSymbol>().Any(completed);
    }
}
