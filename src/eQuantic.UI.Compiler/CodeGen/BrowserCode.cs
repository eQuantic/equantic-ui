using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The code a component runs in the browser once it holds what the server loaded: its own members, and every method,
/// accessor and constructor of the source they call, the components they compose included (#2922).
/// <para>
/// It answers two questions about a class whose value the server sends. Whether any of it runs the class's own code
/// (<see cref="Runs"/>), which a value rebuilt from its data alone has not got; and whether what runs reads a field the
/// wire does not carry (<see cref="ReaderOf"/>).
/// </para>
/// <para>
/// The component's constructors and initializers are left out, but for a callback made there: they run before what the
/// server loaded is there. So is a private member nothing here names, which only the server's code calls. A member is
/// followed by what the call binds to, and by each override and implementation of it the source has, since the one that
/// answers may be of any class below.
/// </para>
/// </summary>
internal sealed class BrowserCode
{
    private readonly Compilation _compilation;
    private readonly OutsideReads _outside;
    /// <summary>What was reached, each with what the code that reached it used it for: true where it only read a property.</summary>
    private readonly Dictionary<ISymbol, bool> _reached = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _walked = new(SymbolEqualityComparer.Default);
    /// <summary>Each field read, with the members whose code reads it.</summary>
    private readonly Dictionary<ISymbol, List<ISymbol>> _reads = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _asText = new(SymbolEqualityComparer.Default);
    /// <summary>The types whose values something asks to be equal or in order: a set's, a dictionary's keys, a list's in <c>Contains</c>.</summary>
    private readonly HashSet<ISymbol> _compared = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _tested = new(SymbolEqualityComparer.Default);
    /// <summary>The types something calls <c>GetType()</c> on a value of, which any class below them answers.</summary>
    private readonly HashSet<ISymbol> _askedWhich = new(SymbolEqualityComparer.Default);
    /// <summary>The types that declare a property something sets, and those of the items of a collection something changes.</summary>
    private readonly HashSet<ISymbol> _set = new(SymbolEqualityComparer.Default);
    private readonly HashSet<ISymbol> _filled = new(SymbolEqualityComparer.Default);
    private readonly Queue<ISymbol> _waiting = new();
    /// <summary>The types of what the component puts where nothing says what it is, and those the code takes such a value for (#3165).</summary>
    private readonly HashSet<ITypeSymbol> _put;
    private readonly HashSet<ITypeSymbol> _takenFor = new(SymbolEqualityComparer.Default);

    /// <param name="chain">The component and its app-declared bases.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    /// <param name="outside">Reads whether what a property works out depends on more than its object.</param>
    /// <param name="put">The types of what the component holds as an <c>object</c> that crosses (<see cref="HeldTypes.PutIn"/>). Its text and
    /// whether it is another are asked with no name of its type.</param>
    public BrowserCode(ComponentChain chain, Compilation compilation, OutsideReads outside, IEnumerable<ITypeSymbol> put)
    {
        (_compilation, _outside) = (compilation, outside);
        _put = new(put, SymbolEqualityComparer.Default);
        foreach (var type in _put)
        {
            Write(type);
            Compare(type);
        }

        foreach (var member in chain.Types.SelectMany(type => type.GetMembers()))
            if (member is IMethodSymbol { MethodKind: not (MethodKind.Constructor or MethodKind.StaticConstructor) } or IPropertySymbol
                && (member.DeclaredAccessibility != Accessibility.Private || member.Name.Contains('.')))
                Reach(member, isRead: false);
        foreach (var type in chain.Types) ReachCallbacksOf(type, chain);
        foreach (var held in chain.Types.SelectMany(type => type.GetMembers()).Select(member => member.TypeHeld()).OfType<ITypeSymbol>())
            foreach (var type in OwnState.ReachedBy(held).Where(FindsByEquality)) Compare(type.TypeArguments[0]);
        Follow();
        FollowWhatIsMadeAgain(chain);
    }

    /// <summary>
    /// Whether the browser runs code of <paramref name="type"/> on a value of it, or tests a value for being one:
    /// anything but a read, or an assignment, of a property the wire carries. One that works its answer out
    /// (<c>Total =&gt; Quantity * Price</c>) is the data that crossed until something the browser runs changes what it is
    /// worked out from, which may be outside the object: a static of the app's, the time, the culture.
    /// </summary>
    public bool Runs(INamedTypeSymbol type)
    {
        // What is held as an `object` is asked what it is by code that names it nowhere, so it is made on its twin.
        if (_put.Contains(type)) return true;
        if (OwnState.ChainOf(type).Any(at => _tested.Contains(at.OriginalDefinition)
            || at.GetMembers().OfType<IFieldSymbol>().Any(field => !field.IsImplicitlyDeclared && !WireMember.IsWritten(field) && Reads(field)))) return true;
        var shown = OwnState.Shown(type).ToDictionary(property => property.Name, StringComparer.Ordinal);
        // A collection of the app's own crosses as the list of its items, which JavaScript goes through as it is.
        var isACollection = OwnState.IsACollection(type);
        var isChanged = new Lazy<bool>(() => Changes(type));
        return MembersOf(type).Any(member => IsReached(member, type, out var isRead)
            && !(isACollection && member.Name.EndsWith(nameof(System.Collections.IEnumerable.GetEnumerator), StringComparison.Ordinal))
            && !(member is IPropertySymbol && shown.TryGetValue(member.Name, out var answering)
                && (isRead ? OwnState.FieldBehind(answering) is not null || !isChanged.Value && !_outside.Of(answering) : IsAutoProperty(answering))));
    }

    /// <summary>
    /// What the browser does that depends on which of the classes below <paramref name="type"/> a value of it is: a test for
    /// one, or a member one of them overrides. Null where it is the same whichever it is.
    /// </summary>
    public ISymbol? AsksWhich(INamedTypeSymbol type, IEnumerable<INamedTypeSymbol> derived)
    {
        var isAsked = OwnState.ChainOf(type).Concat(type.AllInterfaces).Any(at => _askedWhich.Contains(at.OriginalDefinition));
        var runs = new Lazy<bool>(() => Runs(type));
        foreach (var below in derived)
        {
            if (isAsked || _tested.Contains(below.OriginalDefinition)) return below;
            foreach (var at in OwnState.ChainOf(below).TakeWhile(at => !SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, type.OriginalDefinition)))
                foreach (var member in at.OriginalDefinition.GetMembers())
                    // What a property answers crossed, whichever class answered it, and stays the answer of the data it is.
                    if (member.IsOverride && IsReached(member, below, out var isRead)
                        && (!(isRead && WireMember.IsWritten(member)) || runs.Value)) return member;
        }

        return null;
    }

    /// <summary>Whether the browser sets a property of a value of <paramref name="type"/>, or of one it holds, or changes a
    /// collection of one.</summary>
    private bool Changes(INamedTypeSymbol type) => OwnState.ReachedBy(type).Any(held =>
        OwnState.ChainOf(held).Any(at => _set.Contains(at.OriginalDefinition))
        || OwnState.Shown(held).SelectMany(property => OwnState.ItemsOf(property.Type)).Any(item => _filled.Contains(item.OriginalDefinition)));

    /// <summary>The types the code takes a value for where nothing says what it is (<see cref="HeldTypes.TakenFor"/>).</summary>
    public IReadOnlyCollection<ITypeSymbol> TakenFor => _takenFor;

    /// <summary>Whether any of it reads <paramref name="member"/>, a member of the component.</summary>
    public bool Reads(ISymbol member) => _reads.ContainsKey(member.OriginalDefinition);

    /// <summary>
    /// The member that runs in the browser and reads <paramref name="hidden"/>, or null when none does, which leaves the
    /// value whole for this component without it. Asked of a type a value the component holds, or is answered with, is of.
    /// </summary>
    public ISymbol? ReaderOf(HiddenMember hidden) => _reads.GetValueOrDefault(hidden.Symbol.OriginalDefinition)?
        .FirstOrDefault(reader => !SymbolEqualityComparer.Default.Equals(reader, hidden.Through?.OriginalDefinition));

    /// <summary>
    /// The types of what the component holds in its members and is answered with by its Server Actions, and the classes a
    /// value of one may be instead: those a value that crossed is of.
    /// </summary>
    private IReadOnlyCollection<INamedTypeSymbol> TypesThatCross(ComponentChain chain)
    {
        var members = chain.Types.SelectMany(type => type.GetMembers()).ToList();
        var types = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        var waiting = new Queue<ITypeSymbol>(members.Select(member => member.TypeHeld())
            .Concat(chain.Types.SelectMany(type => type.InstanceConstructors).SelectMany(made => made.Parameters).Select(parameter => parameter.Type))
            .Concat(members.OfType<IMethodSymbol>().Where(ServerActionMark.IsOn).Select(action => action.ReturnType))
            .Concat(_put).Concat(_put.Count > 0 ? _takenFor : [])
            .OfType<ITypeSymbol>());
        while (waiting.TryDequeue(out var held))
            foreach (var type in OwnState.ReachedBy(held))
                if (types.Add(type))
                    foreach (var below in DerivedClasses.Of(type, _compilation)) waiting.Enqueue(below);
        return types;
    }

    /// <summary>
    /// A property the wire carries is read off what arrived, and its own code is followed only where the browser runs the
    /// class's: the value is then made on its twin, whose getter answers. What that code reaches may be what makes the browser
    /// run another class's, so they are all asked again until nothing more is reached, whichever member is asked about first.
    /// </summary>
    private void FollowWhatIsMadeAgain(ComponentChain chain)
    {
        var crossing = TypesThatCross(chain).Where(type => type.Locations.Any(location => location.IsInSource)).ToList();
        int known;
        do
        {
            known = _walked.Count;
            foreach (var type in crossing)
                if (Runs(type) || AsksWhich(type, DerivedClasses.Of(type, _compilation)) is not null)
                    foreach (var member in MembersOf(type))
                        if (IsReached(member, type, out _)) Walk(member);
            Follow();
        }
        while (known != _walked.Count);
    }

    private static IEnumerable<ISymbol> MembersOf(INamedTypeSymbol type) =>
        (type.TypeKind == TypeKind.Interface ? type.AllInterfaces.Prepend(type) : OwnState.ChainOf(type))
        .SelectMany(at => at.OriginalDefinition.GetMembers())
        // A class has the code of an interface's default member it writes none for, one that answers another interface's
        // member (`void IDisposable.Dispose() { … }`) included.
        .Concat(type.TypeKind == TypeKind.Interface ? [] : type.AllInterfaces.SelectMany(face => face.GetMembers())
            .Where(contract => !contract.IsStatic)
            .Select(type.FindImplementationForInterfaceMember)
            .Where(member => member is { IsAbstract: false, ContainingType.TypeKind: TypeKind.Interface })
            .Select(member => member!.OriginalDefinition)
            .Distinct<ISymbol>(SymbolEqualityComparer.Default))
        .Where(member => member is IMethodSymbol { MethodKind: not (MethodKind.Constructor or MethodKind.StaticConstructor), AssociatedSymbol: null }
            or IPropertySymbol or IEventSymbol && !member.IsStatic);

    private static bool IsAutoProperty(ISymbol member) => member is IPropertySymbol property && PropertyStore.SlotOf(property) is not null
        && property.Name.ToCamelCase() == PropertyStore.SlotOf(property);

    private bool IsReached(ISymbol member, INamedTypeSymbol type, out bool isRead)
    {
        // What C# writes for a record overrides `object`'s in every one of them, so an `object` asked for its text names none.
        for (var at = member; at is not null && !(member.IsImplicitlyDeclared && at.ContainingType.SpecialType == SpecialType.System_Object); at = at.Overridden())
            if (_reached.TryGetValue(at.OriginalDefinition, out isRead)) return true;
        foreach (var contract in type.AllInterfaces.SelectMany(face => face.GetMembers()))
            if (_reached.TryGetValue(contract.OriginalDefinition, out isRead)
                && SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(contract)?.OriginalDefinition, member)) return true;
        isRead = false;
        return member switch
        {
            // Written into a text, compared, or a dictionary's key: no name in the source says so.
            IMethodSymbol { Name: nameof(ToString), Parameters.Length: 0 } => OwnState.ChainOf(type).Any(at => _asText.Contains(at.OriginalDefinition)),
            // One that answers the interface alone (`bool IEquatable<Order>.Equals(Order? other)`) is named by it too.
            IMethodSymbol method when method.Name[(method.Name.LastIndexOf('.') + 1)..] is nameof(Equals) or nameof(GetHashCode) or nameof(IComparable.CompareTo) =>
                OwnState.ChainOf(type).Any(at => _compared.Contains(at.OriginalDefinition)),
            _ => false,
        };
    }

    /// <summary>A constructor and an initializer run before what the server loaded is there, and what they hand on to be
    /// called runs after: <c>_clock = new(Tick)</c>, <c>_load = () =&gt; Load()</c>.</summary>
    private void ReachCallbacksOf(INamedTypeSymbol type, ComponentChain chain)
    {
        foreach (var declaration in type.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>())
        {
            if (_compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
            foreach (var node in InitializersOf(declaration).Concat(declaration.Members.OfType<ConstructorDeclarationSyntax>()).SelectMany(start => start.DescendantNodes()))
                if (node is AnonymousFunctionExpressionSyntax callback)
                    foreach (var inner in callback.DescendantNodes()) Read(inner, type, model);
                else if (node is SimpleNameSyntax name && name.WithReceiver().Parent is not InvocationExpressionSyntax
                    && model.GetSymbolInfo(name).Symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } named && chain.IndexOf(named.ContainingType) >= 0)
                    Reach(named, isRead: false);
        }
    }

    private void Reach(ISymbol symbol, bool isRead)
    {
        var member = symbol.OriginalDefinition;
        if (_reached.TryGetValue(member, out var wasRead) && (isRead || !wasRead)) return;
        _reached[member] = isRead;
        // A property the wire carries answers from the wire, unless the browser runs the class's code (FollowWhatIsMadeAgain).
        if (!(isRead && WireMember.IsWritten(member))) Walk(member);
        foreach (var answering in AnsweredBelow(member)) Reach(answering, isRead);
    }

    /// <summary>The members a call of <paramref name="member"/> may run instead: what each class of the source below a base
    /// overrides it with, or implements an interface's with.</summary>
    private IEnumerable<ISymbol> AnsweredBelow(ISymbol member)
    {
        if (member.IsStatic || member.ContainingType is not { } declaring || !declaring.Locations.Any(location => location.IsInSource)) return [];
        var isOfAnInterface = declaring.TypeKind == TypeKind.Interface;
        if (!isOfAnInterface && !(member.IsVirtual || member.IsAbstract || member.IsOverride)) return [];
        return DerivedClasses.Of(declaring, _compilation).Where(type => !type.IsHostOnly()).SelectMany(type => isOfAnInterface
            ? type.AllInterfaces.SelectMany(face => face.GetMembers(member.Name))
                .Where(contract => SymbolEqualityComparer.Default.Equals(contract.OriginalDefinition, member))
                .Select(type.FindImplementationForInterfaceMember).OfType<ISymbol>()
            : type.Chain(_compilation).OverridesOf(member));
    }

    private void Walk(ISymbol member)
    {
        if (_walked.Add(member.OriginalDefinition)) _waiting.Enqueue(member.OriginalDefinition);
    }

    private void Follow()
    {
        while (_waiting.TryDequeue(out var member))
        {
            if (IsTheServers(member)) continue;
            foreach (var reference in member.ReadDeclarations())
            {
                var declaration = reference.GetSyntax();
                if (_compilation.ModelOf(declaration.SyntaxTree) is not { } model) continue;
                foreach (var body in BodiesOf(declaration))
                    foreach (var node in body.DescendantNodesAndSelf())
                        Read(node, member, model);
            }
        }
    }

    /// <summary>Whether the browser never runs the body: a <c>[ServerOnly]</c> member's, a Server Action's, a prefetch's.</summary>
    public static bool IsTheServers(ISymbol member) =>
        PlainClassModule.IsServerOnly(member) || ServerActionMark.IsOn(member)
        || member is IMethodSymbol method && ServerWrites.IsPrefetch(method);

    /// <summary>What of a declaration runs when it is reached: a type's own is what its primary constructor starts.</summary>
    public static IEnumerable<SyntaxNode> BodiesOf(SyntaxNode declaration) => declaration switch
    {
        PropertyDeclarationSyntax property => new SyntaxNode?[] { property.ExpressionBody, property.AccessorList }.OfType<SyntaxNode>(),
        IndexerDeclarationSyntax indexer => new SyntaxNode?[] { indexer.ExpressionBody, indexer.AccessorList }.OfType<SyntaxNode>(),
        ConstructorDeclarationSyntax { Parent: TypeDeclarationSyntax type } constructor => [constructor, .. InitializersOf(type)],
        TypeDeclarationSyntax type => InitializersOf(type),
        BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax => [declaration],
        _ => [],
    };

    private static IEnumerable<SyntaxNode> InitializersOf(TypeDeclarationSyntax type) =>
        type.Members.SelectMany(member => member switch
        {
            FieldDeclarationSyntax field => field.Declaration.Variables.Select(variable => (SyntaxNode?)variable.Initializer),
            PropertyDeclarationSyntax property => [property.Initializer],
            _ => [],
        }).Append(type.BaseList).OfType<SyntaxNode>();

    private void Read(SyntaxNode node, ISymbol member, SemanticModel model)
    {
        switch (node)
        {
            case SimpleNameSyntax name:
                Named(name, member, model);
                break;
            case BaseObjectCreationExpressionSyntax creation when model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor:
                Construct(constructor);
                break;
            case AssignmentExpressionSyntax apart when model.GetDeconstructionInfo(apart).Method is { } deconstruct:
                Reach(deconstruct, isRead: false);
                break;
            case ElementAccessExpressionSyntax or ElementBindingExpressionSyntax or BinaryExpressionSyntax or PrefixUnaryExpressionSyntax
                or PostfixUnaryExpressionSyntax or CastExpressionSyntax or AssignmentExpressionSyntax:
                if (model.GetSymbolInfo(node).Symbol is { } used and (IPropertySymbol or IMethodSymbol { MethodKind: not MethodKind.BuiltinOperator }))
                    Reach(used, isRead: false);
                if (node is BinaryExpressionSyntax two && ComparesTwoRecords(two, model) is { } record) Compare(record);
                break;
            case ForEachVariableStatementSyntax items when model.GetDeconstructionInfo(items).Method is { } deconstruct:
                Reach(deconstruct, isRead: false);
                break;
            case RecursivePatternSyntax { PositionalPatternClause: not null } parts
                when model.GetOperation(parts) is IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol deconstruct }:
                Reach(deconstruct, isRead: false);
                break;
        }

        if (node is CommonForEachStatementSyntax loop && model.GetForEachStatementInfo(loop).GetEnumeratorMethod is { } enumerator)
            Reach(enumerator, isRead: false);

        // A `using` disposes what it holds, and no name says so.
        if (DisposedBy(node, model) is INamedTypeSymbol owned)
            foreach (var face in owned.AllInterfaces.Where(face => face.ToDisplayString() is "System.IDisposable" or "System.IAsyncDisposable")) Takes(owned, face);

        if (node is ElementAccessExpressionSyntax element && IsAssigned(element)) Fill(model.GetTypeInfo(element.Expression).Type);
        if (node is ExpressionSyntax expression) Converted(expression, model);
        if (Tested(node, model) is INamedTypeSymbol type) _tested.Add(type.OriginalDefinition);
        if (HeldTypes.TakenFor(node, model) is { } taken) _takenFor.Add(taken);
    }

    private static ITypeSymbol? DisposedBy(SyntaxNode node, SemanticModel model) => node switch
    {
        UsingStatementSyntax { Expression: { } held } => model.GetTypeInfo(held).Type,
        UsingStatementSyntax { Declaration.Type: { } type } => model.GetTypeInfo(type).Type,
        LocalDeclarationStatementSyntax { UsingKeyword.RawKind: not 0 } local => model.GetTypeInfo(local.Declaration.Type).Type,
        _ => null,
    };

    /// <summary>The type <paramref name="node"/> asks a value to be of: a pattern's, a <c>case</c>'s, an <c>is</c>'s and an
    /// <c>as</c>'s, and one a base is taken for, by a cast or by a loop that names the type of its items.</summary>
    private static ITypeSymbol? Tested(SyntaxNode node, SemanticModel model) => node switch
    {
        ExpressionSyntax { Parent: DeclarationPatternSyntax or ConstantPatternSyntax or TypePatternSyntax or RecursivePatternSyntax or CaseSwitchLabelSyntax
            or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression or (int)SyntaxKind.AsExpression } } named => model.GetSymbolInfo(named).Symbol as INamedTypeSymbol,
        CastExpressionSyntax cast when model.GetOperation(cast) is IConversionOperation { Conversion: { IsReference: true, IsImplicit: false } } => model.GetTypeInfo(cast).Type,
        ForEachStatementSyntax loop when model.GetForEachStatementInfo(loop).ElementConversion is { IsReference: true, IsExplicit: true } => model.GetDeclaredSymbol(loop)?.Type,
        _ => null,
    };

    private void Named(SimpleNameSyntax name, ISymbol member, SemanticModel model)
    {
        switch (model.GetSymbolInfo(name).Symbol)
        {
            case IFieldSymbol or IParameterSymbol or IEventSymbol when model.GetSymbolInfo(name).Symbol is { } field:
                if (!IsOnlyAssigned(name)) IsReadBy(field, member);
                if (field is IFieldSymbol && WireMember.IsWritten(field)) IsSet(field, name);
                if (field is IEventSymbol) Reach(field, isRead: false);
                break;
            case IPropertySymbol property:
                if (!IsOnlyAssigned(name)) IsReadBy(property, member);
                Reach(property, isRead: !IsAssigned(name.WithReceiver()));
                IsSet(property, name);
                break;
            case IMethodSymbol method:
                Reach(method.ReducedFrom ?? method, isRead: false);
                if (!method.OriginalDefinition.Locations.Any(location => location.IsInSource)) Handed(method, name, member, model);
                break;
        }
    }

    /// <summary>Notes a member of an object something sets. One just made is set as it is made: <c>new Order { Quantity = 2 }</c>.</summary>
    private void IsSet(ISymbol member, SimpleNameSyntax name)
    {
        if (IsAssigned(name.WithReceiver()) && name.Parent?.Parent is not InitializerExpressionSyntax) _set.Add(member.ContainingType.OriginalDefinition);
    }

    /// <summary>
    /// What .NET's own code asks of the values a call hands it, which no name in the source says: whether two are equal
    /// or in order (<c>_lines.Contains(line)</c>, <c>_lines.Order()</c>), what one's text is
    /// (<c>string.Join(", ", _lines)</c>), what type it is, and what an interface it takes one as declares.
    /// </summary>
    private void Handed(IMethodSymbol method, SimpleNameSyntax name, ISymbol member, SemanticModel model)
    {
        var receiver = name.Parent is MemberAccessExpressionSyntax access && access.Name == name
            ? model.GetTypeInfo(access.Expression).Type : null;
        // Asked of an `object` it says nothing of which: an `Equals(object other)` asks it of whatever it is handed.
        if (method is { Name: nameof(GetType), Parameters.Length: 0 } && (receiver ?? member.ContainingType) is INamedTypeSymbol asked)
        {
            _tested.Add(asked.OriginalDefinition);
            _askedWhich.Add(asked.OriginalDefinition);
        }

        if (method is { Name: "OfType" or "Cast", TypeArguments: [INamedTypeSymbol wanted] }) _tested.Add(wanted.OriginalDefinition);
        if (method.ReducedFrom?.Parameters[0].Type is INamedTypeSymbol { TypeKind: TypeKind.Interface } taken && receiver is not null) Takes(receiver, taken);
        if (HeldChanges.ChangesACollection(method.Name)) Fill(method.ContainingType);
        var held = method.TypeArguments.Concat(method.ContainingType?.TypeArguments ?? []);
        if (method.ContainingType?.SpecialType == SpecialType.System_String)
            foreach (var type in held) Write(type);
        if (method.Name is "Contains" or "IndexOf" or "LastIndexOf" or "Remove" or "Equals" or "SequenceEqual" or "Distinct" or "Union"
                or "Except" or "Intersect" or "GroupBy" or "ToLookup" or "ToDictionary" or "ToHashSet" or "Join" or "CountBy"
                or "Sort" or "Order" or "OrderDescending" or "OrderBy" or "OrderByDescending" or "ThenBy" or "ThenByDescending"
                or "Min" or "Max" or "MinBy" or "MaxBy" or "DistinctBy" or "UnionBy" or "ExceptBy" or "IntersectBy" or "BinarySearch" or "Compare")
            foreach (var type in ComparedBy(method, held, name, model)) Compare(type);
    }

    /// <summary>What a call of .NET's compares of what it holds: the keys where it takes a way to one
    /// (<c>_lines.OrderBy(line => line.Name)</c>, <c>_lines.Max(line => line.Price)</c>), nothing where it is handed the
    /// comparison itself, and the items otherwise.</summary>
    private static IEnumerable<ITypeSymbol> ComparedBy(IMethodSymbol method, IEnumerable<ITypeSymbol> held, SimpleNameSyntax name, SemanticModel model)
    {
        if (method.Parameters.Any(parameter => parameter.Type.Name == nameof(Comparison<object>))) return [];
        var key = method.TypeParameters.FirstOrDefault(parameter => parameter.Name == "TKey")
            ?? (method.Name is "Min" or "Max" ? method.TypeParameters.FirstOrDefault(parameter => parameter.Name == "TResult") : null);
        return key is null ? held : [method.TypeArguments[key.Ordinal], .. KeysOf(name, model)];
    }

    /// <summary>What a selector's keys are before they are held as an <c>object</c> or an interface, which says of none of them
    /// what it compares: <c>line =&gt; (object)line.Weight</c>.</summary>
    private static IEnumerable<ITypeSymbol> KeysOf(SimpleNameSyntax name, SemanticModel model)
    {
        var call = name.FirstAncestorOrSelf<InvocationExpressionSyntax>();
        var keys = call?.ArgumentList.Arguments.Select(argument => argument.Expression).OfType<LambdaExpressionSyntax>().FirstOrDefault()?.Body switch
        {
            ExpressionSyntax key => [key],
            BlockSyntax block => block.DescendantNodes(node => node is not AnonymousFunctionExpressionSyntax and not LocalFunctionStatementSyntax)
                .OfType<ReturnStatementSyntax>().Select(answer => answer.Expression).OfType<ExpressionSyntax>(),
            _ => Enumerable.Empty<ExpressionSyntax>(),
        };
        return keys.SelectMany(key => key.DescendantNodesAndSelf(Shows)).OfType<ExpressionSyntax>().Select(key => model.GetTypeInfo(key).Type).OfType<ITypeSymbol>();
    }

    /// <summary>Whether what <paramref name="key"/> is made of may be the key itself, or an item of it.</summary>
    private static bool Shows(SyntaxNode key) => key is ParenthesizedExpressionSyntax or CastExpressionSyntax or ConditionalExpressionSyntax
        or TupleExpressionSyntax or ArgumentSyntax or PostfixUnaryExpressionSyntax or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression or (int)SyntaxKind.AsExpression };

    /// <summary>The record whose <c>==</c> or <c>!=</c>, which C# writes and no name says, compares two values. A test for null
    /// compares none.</summary>
    private static INamedTypeSymbol? ComparesTwoRecords(BinaryExpressionSyntax two, SemanticModel model) =>
        model.GetSymbolInfo(two).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator, IsImplicitlyDeclared: true, ContainingType: { IsRecord: true } record }
        && !two.Left.IsKind(SyntaxKind.NullLiteralExpression) && !two.Right.IsKind(SyntaxKind.NullLiteralExpression) ? record : null;

    private void Compare(ITypeSymbol type) => _compared.UnionWith(OwnState.PartsOf(type).Select(part => part.OriginalDefinition));

    private void Write(ITypeSymbol type) => _asText.UnionWith(OwnState.PartsOf(type).Select(part => part.OriginalDefinition));

    private void Fill(ITypeSymbol? collection)
    {
        foreach (var item in OwnState.ItemsOf(collection)) _filled.Add(item.OriginalDefinition);
    }

    /// <summary>Whether a collection finds its items, or its keys, by asking them.</summary>
    private static bool FindsByEquality(INamedTypeSymbol type) => type.TypeArguments.Length > 0
        && (type.IsDictionary() || BoundaryShape.CollectionClass(type) is "set" or "sortedSet");

    /// <summary>Code the build has no source of may call each member of an interface it takes a value as.</summary>
    private void Takes(ITypeSymbol value, INamedTypeSymbol face)
    {
        if (value is not INamedTypeSymbol { TypeKind: TypeKind.Class } type || !OwnState.IsAClassOfTheSource(type)
            || face.Locations.Any(location => location.IsInSource)) return;
        foreach (var member in face.AllInterfaces.Prepend(face).SelectMany(at => at.GetMembers())) Reach(member, isRead: false);
    }

    /// <summary>A constructor reads the object it makes, never the one that crossed.</summary>
    private void IsReadBy(ISymbol field, ISymbol member)
    {
        if (member is IMethodSymbol { MethodKind: MethodKind.Constructor }) return;
        if (_reads.TryGetValue(field.OriginalDefinition, out var known)) known.Add(member);
        else _reads[field.OriginalDefinition] = [member];
    }

    /// <summary>A type the browser constructs runs its constructor, and what the framework calls of it: each member that
    /// overrides or implements one the build has no source of, a component's <c>Build</c> above all.</summary>
    private void Construct(IMethodSymbol constructor)
    {
        Reach(constructor, isRead: false);
        foreach (var type in OwnState.ChainOf(constructor.ContainingType))
            foreach (var member in type.OriginalDefinition.GetMembers())
                if (member.Overridden() is { } called && !Root(called).Locations.Any(location => location.IsInSource)
                    && member.Name is not (nameof(ToString) or nameof(Equals) or nameof(GetHashCode)))
                    Reach(member, isRead: false);

        static ISymbol Root(ISymbol member)
        {
            while (member.Overridden() is { } below) member = below;
            return member;
        }
    }

    /// <summary>What no name says: a conversion a type declares, a value written into a text, and one handed to .NET's own code
    /// as an <c>object</c>, which has nothing to ask of it but its text and whether it is another
    /// (<c>string.Format("{0}", _cart)</c>, <c>object.Equals(_one, _other)</c>).</summary>
    private void Converted(ExpressionSyntax expression, SemanticModel model)
    {
        if (model.GetConversion(expression).MethodSymbol is { } conversion) Reach(conversion, isRead: false);
        var isText = expression.Parent is InterpolationSyntax
            || expression.Parent is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } sum
                && model.GetTypeInfo(sum).Type?.SpecialType == SpecialType.System_String;
        if (isText && model.GetTypeInfo(expression).Type is INamedTypeSymbol { SpecialType: SpecialType.None } written)
        {
            Write(written);
            if (written.AllInterfaces.FirstOrDefault(face => face.ToDisplayString() == "System.IFormattable") is { } formatted) Takes(written, formatted);
        }

        if (expression.Parent is ArgumentSyntax { Parent.Parent: { } call }
            && model.GetTypeInfo(expression) is { Type: INamedTypeSymbol { SpecialType: SpecialType.None } boxed, ConvertedType.SpecialType: SpecialType.System_Object }
            && model.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: not (nameof(ReferenceEquals) or nameof(ArgumentNullException.ThrowIfNull)) } taking
            && !taking.OriginalDefinition.Locations.Any(location => location.IsInSource))
        {
            Write(boxed);
            Compare(boxed);
        }

        if (model.GetTypeInfo(expression) is { Type: { } given, ConvertedType: INamedTypeSymbol { TypeKind: TypeKind.Interface } taken }) Takes(given, taken);
    }

    private static bool IsAssigned(ExpressionSyntax target) => target.Ancestors().Take(2).Any(outer => ComponentChain.TargetOf(outer) == target);

    private static bool IsOnlyAssigned(SimpleNameSyntax name) => name.WithReceiver() is var target
        && target.Parent is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } write && write.Left == target;
}
