using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// What the construction of a class gives the fields it keeps to itself, which the browser's own construction gives them
/// too (#2922): a list no method fills, a text worked out from a parameter.
/// <para>
/// A field any other code of the class changes is not one of them, whichever object the code is given: a method, a static
/// one that restores a value, one of a type inside it. A setter the wire's value goes through is not such code, where it
/// gives the field that value: the browser runs it too. Nor is <c>??=</c>, which makes again what is missing.
/// </para>
/// <para>
/// Of an object made where it is given (<see cref="MadeInPlace"/>) no method of the class ran but those its constructor
/// calls and the setters its initializer goes through, so what any other changes is as the constructor left it.
/// </para>
/// </summary>
internal sealed class Construction
{
    private readonly INamedTypeSymbol _type;
    private readonly Compilation _compilation;
    private readonly OutsideReads _outside;
    private readonly IMethodSymbol? _constructor;
    /// <summary>What the class's code changes, and what of that the making of an object already does.</summary>
    private readonly HashSet<ISymbol> _changed, _changedInMaking;
    /// <summary>What starts from what a constructor is given, and what one of several assigns.</summary>
    private readonly HashSet<ISymbol> _fed = new(SymbolEqualityComparer.Default);
    /// <summary>What starts from the time, a new identifier, a random number or a static that counts, itself or through what it
    /// calls, which is another on each side.</summary>
    private readonly HashSet<ISymbol> _varies = new(SymbolEqualityComparer.Default);
    private readonly bool _isAlone;
    private readonly Lazy<bool> _isGivenBack, _isGivenBackInMaking;

    /// <param name="type">A class of the app's source.</param>
    /// <param name="compilation">The compilation it is read from.</param>
    /// <param name="changes">Reads what the class's code does to what it holds.</param>
    /// <param name="outside">Reads whether what a field starts with depends on more than the object.</param>
    public Construction(INamedTypeSymbol type, Compilation compilation, HeldChanges changes, OutsideReads outside)
    {
        (_type, _compilation, _outside, _constructor) = (type, compilation, outside, ClassTwin.ConstructorOf(type));
        var chain = new ComponentChain(type);
        var setters = OwnState.Shown(type).Select(property => property.SetMethod?.OriginalDefinition).OfType<ISymbol>()
            .ToHashSet(SymbolEqualityComparer.Default);
        _isAlone = chain.Types.All(at => at.InstanceConstructors.Length == 1);
        var made = chain.Types.SelectMany(at => at.InstanceConstructors)
            .Where(constructor => constructor.ReadDeclarations().Any(reference => reference.GetSyntax() is ConstructorDeclarationSyntax)).ToList();
        _changed = ChangedBy(chain.Types.SelectMany(MethodsOf).Where(method => !setters.Contains(method.OriginalDefinition)), _ => true);
        // What the one constructor there is does with nothing given to it, it does in the browser too.
        var isTheSame = _isAlone && _constructor is { Parameters.Length: 0 };
        _changedInMaking = ChangedBy(made, work => !made.Contains(work.Method, SymbolEqualityComparer.Default)
            && (!isTheSame || outside.In(work.At)));
        _changedInMaking.UnionWith(ChangedBy(setters.OfType<IMethodSymbol>(), _ => true));
        _isGivenBack = new(() => _constructor!.Parameters.All(parameter => IsGivenBack(parameter, _changed)));
        _isGivenBackInMaking = new(() => _constructor!.Parameters.All(parameter => IsGivenBack(parameter, _changedInMaking)));
        foreach (var at in chain.Types) ReadTheStartOf(at, chain);

        HashSet<ISymbol> ChangedBy(IEnumerable<IMethodSymbol> methods, Func<HeldWork, bool> counts)
        {
            var writes = new MemberWrites(chain, compilation);
            foreach (var method in methods) writes.Read(method);
            return writes.Work
                .Where(work => !work.At.IsKind(SyntaxKind.CoalesceAssignmentExpression) && changes.MayChange(work) && counts(work))
                .SelectMany(work => setters.Contains(work.Method.OriginalDefinition) && changes.IsGivenAgain(work)
                    ? changes.LeavesBehind(work, type) : changes.LeavesBehind(work, type).Append(work.Member.OriginalDefinition))
                .ToHashSet(SymbolEqualityComparer.Default);
        }
    }

    /// <summary>
    /// Whether <paramref name="member"/> holds the same in every object of the class, so any the browser has stands for
    /// the server's. With <paramref name="isRebuilt"/>, where the browser makes the object from what arrived, one worked
    /// out from what the constructor is given counts too, as long as what arrives is what it was given. With
    /// <paramref name="isMadeInPlace"/>, only what the making of an object does counts as a change, which the source shows
    /// whole: code outside the class may change one that is not private, and none ran yet. What the constructor took is still
    /// what the wire gives back then only with <paramref name="isLeftSo"/>, where nothing worked on the object after.
    /// </summary>
    public bool Makes(ISymbol member, bool isRebuilt, bool isMadeInPlace, bool isLeftSo)
    {
        var kept = member.OriginalDefinition;
        var changed = isMadeInPlace ? _changedInMaking : _changed;
        // Nobody listens yet to an object just made: who does subscribes to the one the browser holds.
        if (kept is IEventSymbol) return !changed.Contains(kept);
        return _constructor is not null && !changed.Contains(kept) && !_varies.Contains(kept) && (isMadeInPlace || IsPrivate(kept) || IsFixed(kept))
            && (!(kept is IParameterSymbol || _fed.Contains(kept)) || isRebuilt && _isAlone && (isMadeInPlace && isLeftSo ? _isGivenBackInMaking : _isGivenBack).Value);
    }

    private static IEnumerable<IMethodSymbol> MethodsOf(INamedTypeSymbol type) => type.GetMembers().OfType<IMethodSymbol>()
        .Where(method => method is { IsImplicitlyDeclared: false, MethodKind: not (MethodKind.Constructor or MethodKind.StaticConstructor) })
        .Concat(type.GetTypeMembers().SelectMany(nested => MethodsOf(nested).Concat(nested.Constructors.Where(made => !made.IsImplicitlyDeclared))));

    private void ReadTheStartOf(INamedTypeSymbol type, ComponentChain chain)
    {
        var parameters = type.PrimaryParameters().Select(parameter => parameter.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var declaration in type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>())
        {
            if (_compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
            foreach (var (declared, start) in StartsIn(declaration))
            {
                if (model.GetDeclaredSymbol(declared) is not { } member) continue;
                if (start.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => parameters.Contains(name.Identifier.ValueText))) _fed.Add(member);
                if (_outside.In(start)) _varies.Add(member);
            }

            foreach (var constructor in declaration.Members.OfType<ConstructorDeclarationSyntax>())
            {
                if (!_isAlone || constructor.ParameterList.Parameters.Count > 0)
                    _fed.UnionWith(constructor.DescendantNodes().OfType<IdentifierNameSyntax>().SelectMany(name => chain.MembersIn(name, model)));
                foreach (var given in constructor.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(given => _outside.In(given.Right)))
                    _varies.UnionWith(chain.MembersReachedBy(given.Left, model));
            }
        }
    }

    private static IEnumerable<(SyntaxNode Declared, EqualsValueClauseSyntax Start)> StartsIn(TypeDeclarationSyntax declaration) =>
        declaration.Members.SelectMany(member => member switch
        {
            FieldDeclarationSyntax fields => fields.Declaration.Variables.Select(variable => (Declared: (SyntaxNode)variable, Start: variable.Initializer)),
            PropertyDeclarationSyntax property => [(property, property.Initializer)],
            _ => [],
        }).Where(started => started.Start is not null).Select(started => (started.Declared, started.Start!));

    /// <summary>Whether two runs of <paramref name="code"/> answer with two values, by what it names itself (<see cref="OutsideReads"/>
    /// follows what it calls).</summary>
    public static bool Varies(SyntaxNode code, SemanticModel model) => code.DescendantNodesAndSelf().Any(node => node switch
    {
        SimpleNameSyntax name => model.GetSymbolInfo(name).Symbol is { ContainingType: { } type } used && type.Name switch
        {
            nameof(Guid) => used.Name is nameof(Guid.NewGuid) or "CreateVersion7",
            nameof(DateTime) or nameof(DateTimeOffset) => used.Name is nameof(DateTime.Now) or nameof(DateTime.UtcNow) or nameof(DateTime.Today),
            nameof(TimeProvider) => used is IMethodSymbol,
            nameof(Environment) => used.Name is nameof(Environment.TickCount) or nameof(Environment.TickCount64),
            nameof(Random) or nameof(System.Diagnostics.Stopwatch) => true,
            _ => false,
        } && BoundaryShape.IsPlatform(type),
        BaseObjectCreationExpressionSyntax made => model.GetTypeInfo(made).Type is INamedTypeSymbol { Name: nameof(Random) } random && BoundaryShape.IsPlatform(random),
        _ => false,
    });

    /// <summary>
    /// Whether the member that shows what the constructor took as <paramref name="parameter"/> still holds it, as it was
    /// given: assigned the parameter and nothing worked out from it, and by nothing else.
    /// </summary>
    private bool IsGivenBack(IParameterSymbol parameter, HashSet<ISymbol> changed)
    {
        if (ClassTwin.MemberOf(parameter, _type) is not { SetMethod: null or { DeclaredAccessibility: Accessibility.Private, IsInitOnly: false } } shown
            || changed.Contains(shown.OriginalDefinition)) return false;
        if (OwnState.FieldBehind(shown) is not { IsWhole: true, Field: var field } || changed.Contains(field.OriginalDefinition)) return false;
        if (field is IParameterSymbol) return true;
        return StartsOf(shown).Concat(StartsOf(field)).ToList() is { Count: > 0 } starts
            && starts.All(start => Bare(start) is IdentifierNameSyntax { Identifier.ValueText: var name } && name == parameter.Name);

        IEnumerable<ExpressionSyntax> StartsOf(ISymbol member) => MemberStarts.Of(member, [parameter.ContainingSymbol], _compilation);
    }

    /// <summary><c>owner</c> of <c>owner ?? throw new ArgumentNullException()</c>, <c>owner!</c> and <c>(owner)</c>.</summary>
    private static ExpressionSyntax Bare(ExpressionSyntax given) => given switch
    {
        ParenthesizedExpressionSyntax inner => Bare(inner.Expression),
        PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } sure => Bare(sure.Operand),
        BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression, Right: ThrowExpressionSyntax } or => Bare(or.Left),
        _ => given,
    };

    private static bool IsPrivate(ISymbol member) =>
        member is IParameterSymbol || member.DeclaredAccessibility == Accessibility.Private;

    /// <summary>Whether nothing outside the type can change what a member holds: a value or a text no other code assigns.</summary>
    private static bool IsFixed(ISymbol member) =>
        member is IFieldSymbol { IsReadOnly: true } or IPropertySymbol { SetMethod: null or { DeclaredAccessibility: Accessibility.Private } }
        && member.TypeHeld() is { } type && (type.IsValueType || type.SpecialType == SpecialType.System_String);
}
