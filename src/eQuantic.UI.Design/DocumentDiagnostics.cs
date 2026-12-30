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

    private DocumentDiagnostics(SyntaxTree tree, HandedSources app)
    {
        _tree = tree;
        _app = app;
        _project = app.ProjectThatHolds(tree.FilePath);
        _sources = app.With(tree).GetSemanticModel(tree);
    }

    /// <summary>What C# says of <paramref name="tree"/> in <paramref name="app"/>, whose build compiled it over
    /// <paramref name="assemblies"/>, in the order of the document.</summary>
    public static IReadOnlyList<Diagnostic> Of(SyntaxTree tree, HandedSources app, IEnumerable<MetadataReference> assemblies) =>
        new DocumentDiagnostics(tree, app).Said(assemblies);

    private IReadOnlyList<Diagnostic> Said(IEnumerable<MetadataReference> assemblies)
    {
        // A pack's types stand in its source and in its assembly, and that is not the app's to mend.
        var said = _sources.GetDiagnostics().Where(diagnostic => diagnostic.Id != "CS0436" || !IsOfAPack(diagnostic)).ToList();
        var errors = said.Where(IsAnError).ToList();
        if (_app.Projects.Count == 0 || errors.Count == 0 && _app.Generated.IsEmpty) return said;

        var built = (_project is null ? _app.OverAssemblies(_app.With(_tree), assemblies) : _app.Alone(_tree, assemblies)).GetSemanticModel(_tree);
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
            && !(Means(_sources, At(error)) && !Means(built, At(error)))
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

    /// <summary>The type a name is looked for in, where the sources can tell it: the one of a in a.b.</summary>
    private INamedTypeSymbol? AskedOf(SyntaxNode name)
    {
        var member = name as MemberAccessExpressionSyntax ?? (name.Parent is MemberAccessExpressionSyntax parent && parent.Name == name ? parent : null);
        return member is null ? null : _sources.GetTypeInfo(member.Expression).Type is INamedTypeSymbol { TypeKind: not TypeKind.Error } type ? type
            : _sources.GetSymbolInfo(member.Expression).Symbol as INamedTypeSymbol;
    }

    private bool IsHere(ISymbol type) => type.DeclaringSyntaxReferences.Any(declaration => declaration.SyntaxTree == _tree);

    /// <summary>Whether an error may be that no file holds what a generator writes: a name, the body of a partial member, the members of a partial
    /// type, or, where every name is known, what a type is and converts to, of one that is <paramref name="completed"/>.</summary>
    private bool MayBeWritten(Diagnostic error, Func<INamedTypeSymbol, bool> completed)
    {
        var at = At(error);
        if (at is BaseTypeDeclarationSyntax declaration) return _sources.GetDeclaredSymbol(declaration) is INamedTypeSymbol type && _app.Generated.Complete(type);
        var name = NameAt(at);
        if (name.RawKind != 0 && !Means(_sources, at)) return _app.Generated.Hold(name.ValueText, AskedOf(at));
        return StatementOf(at).DescendantNodesAndSelf().OfType<ExpressionSyntax>().Select(expression => _sources.GetTypeInfo(expression))
            .SelectMany(info => new[] { info.Type, info.ConvertedType }).OfType<INamedTypeSymbol>().Any(completed);
    }
}
