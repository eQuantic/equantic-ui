using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Where an instance property of a twin keeps its value (#591, #615). A C# property is a pair of
/// methods, virtual where the property is, and an auto-property's are the compiler's, over a backing
/// field of the type that declares it, which its initializer writes. In JavaScript a write under the
/// property's name reaches the first accessor of that name along the prototype chain, and an instance's
/// own value hides every accessor on the prototype, so a property a derived type overrides cannot be
/// held under its own name:
/// <list type="bullet">
/// <item>an abstract or a computed property keeps nothing;</item>
/// <item>a property with a backing field and an accessor of its own (one that uses <c>field</c>, or
/// writes one accessor and leaves the other to the compiler), and an auto-property declared
/// <c>virtual</c> or <c>override</c>, keep a STORE of their own, <c>$name</c>
/// (<see cref="TwinName.BackingSlot"/>), which accessors on the prototype read and write, and which the
/// twin's constructor starts. Each level of a chain has one of its own, as in C#: an override's slot names
/// its type;</item>
/// <item>every other auto-property keeps its value under its own name, the cheapest read there is: no
/// override can reach it.</item>
/// </list>
/// The syntax answers exactly, since a property a derived type may override says <c>virtual</c> or
/// <c>abstract</c>, and one that overrides says <c>override</c>.
/// </summary>
internal static class PropertyStore
{
    /// <summary>Whether every accessor of <paramref name="property"/> is the compiler's.</summary>
    public static bool IsAuto(PropertyDeclarationSyntax property) =>
        property.ExpressionBody is null
        && property.AccessorList?.Accessors is { Count: > 0 } accessors
        && accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null);

    /// <summary>Whether <paramref name="property"/> has a backing field: it uses <c>field</c>, or an
    /// accessor of it is the compiler's.</summary>
    private static bool HasBackingField(PropertyDeclarationSyntax property) =>
        FieldExpressionStrategy.UsesBackingField(property)
        || property.AccessorList?.Accessors.Any(accessor => accessor.Body is null && accessor.ExpressionBody is null) == true;

    /// <summary>Whether <paramref name="property"/>, an instance one, keeps its value in a store of its
    /// own: it has a backing field and an accessor of its own, or it is an auto-property an override can
    /// reach.</summary>
    public static bool KeepsAStore(PropertyDeclarationSyntax property) =>
        !property.Modifiers.Any(SyntaxKind.StaticKeyword)
        && !property.Modifiers.Any(SyntaxKind.AbstractKeyword)
        && HasBackingField(property)
        && (!IsAuto(property)
            || property.Modifiers.Any(SyntaxKind.VirtualKeyword) || property.Modifiers.Any(SyntaxKind.OverrideKeyword));

    /// <summary>
    /// The slot an instance property's value lives in on each instance: its store, its own twin name for
    /// an auto-property no override can reach, and none for an abstract, a computed or a static one.
    /// </summary>
    public static string? SlotOf(PropertyDeclarationSyntax property) =>
        KeepsAStore(property) ? FieldExpressionStrategy.BackingSlot(property)
        : IsKeptUnderItsName(property) ? TwinName.Of(property.Identifier.ValueText)
        : null;

    /// <summary>
    /// The slot of an instance property by its symbol, by the rule the source generator names a store with in the hydration
    /// manifest (<see cref="ComponentChain.KeepsItsOwnStore"/>), so what the server sends for one lands where the twin keeps
    /// it. An override's slot names its type.
    /// </summary>
    public static string? SlotOf(IPropertySymbol property) =>
        ComponentChain.KeepsItsOwnStore(property, property.ReadDeclarations().AsEnumerable())
            ? TwinName.BackingSlot(property.Name, property.IsOverride ? property.ContainingType.TwinTypeName() : null)
        : ComponentChain.KeepsAStore(property) ? TwinName.Of(property.Name)
        : null;

    /// <summary>Whether an instance property of a class, a record or a struct keeps its value under its
    /// own name: an auto-property no override can reach, which the twin holds as a field, so reading it
    /// runs nothing.</summary>
    public static bool IsKeptUnderItsName(PropertyDeclarationSyntax property) =>
        !property.Modifiers.Any(SyntaxKind.StaticKeyword) && !property.Modifiers.Any(SyntaxKind.AbstractKeyword)
        && IsAuto(property) && !KeepsAStore(property);

    /// <summary>Whether a property a name binds is kept so, a record's positional one included. One read from an assembly
    /// is taken by what an override can reach, since its accessors are not to be read there: <c>this</c> reaches it
    /// whichever way its twin holds it.</summary>
    public static bool IsHeldByTheObject(IPropertySymbol property)
    {
        if (property is { IsStatic: true } or { IsIndexer: true }) return false;
        var declarations = property.OriginalDefinition.ReadDeclarations();
        return declarations.Any()
            ? declarations.Any(reference => reference.GetSyntax() switch
            {
                PropertyDeclarationSyntax declared => IsKeptUnderItsName(declared),
                var declared => declared is ParameterSyntax,
            })
            : property is { IsVirtual: false, IsAbstract: false, IsOverride: false };
    }

    /// <summary>
    /// The accessors an override inherits: C# lets it declare only the getter, or only the setter, of a
    /// property whose base has both, and the other is the base's. A JavaScript accessor is one property
    /// with both halves, so a getter alone on the derived prototype hides the base's setter, and the twin
    /// writes the half it inherits as one that forwards to <c>super</c>. Asked of the symbol, whose
    /// overrides lead to the declaration that has the accessor; nothing where there is no model.
    /// </summary>
    public static (bool Getter, bool Setter) Inherited(PropertyDeclarationSyntax property, SemanticModel? model)
    {
        if (!property.Modifiers.Any(SyntaxKind.OverrideKeyword)
            || model?.GetDeclaredSymbol(property) is not IPropertySymbol { OverriddenProperty: { } overridden })
            return (false, false);
        var declaresGetter = property.ExpressionBody is not null
            || property.AccessorList?.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) == true;
        var declaresSetter = property.AccessorList?.Accessors.Any(accessor =>
            accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration)) == true;
        return (!declaresGetter && Along(overridden, candidate => candidate.GetMethod is not null),
            !declaresSetter && Along(overridden, candidate => candidate.SetMethod is not null));
    }

    /// <summary>
    /// Whether the store <paramref name="property"/> keeps is an override's, which the base's constructor may
    /// already have written, through the setter it overrides, when the twin comes to start it: C# started it
    /// before that constructor ran, so the twin starts it only where nothing was written, and declares it for
    /// TypeScript alone, since a class field would be defined over what was written.
    /// </summary>
    public static bool KeepsAnOverridesStore(PropertyDeclarationSyntax property) =>
        KeepsAStore(property) && property.Modifiers.Any(SyntaxKind.OverrideKeyword);

    /// <summary>
    /// The store <paramref name="place"/> writes when it names a property with no setter: C# lets only the
    /// constructor and the initializers of the type that declares it write one, and writes the backing field, past
    /// every override. Through the accessor the twin gives it for hydration, a base's <c>Title = title;</c> reached the
    /// store of the type that overrides it. Null for any other read or write, which goes to the property.
    /// </summary>
    public static string? WrittenWithNoSetter(ISymbol? symbol, SyntaxNode place) =>
        symbol is IPropertySymbol { SetMethod: null, IsStatic: false, IsIndexer: false } property && place.IsWritten()
            && property.ContainingType.ResolveComponentBase() != ComponentBaseKind.HtmlElement
            && property.ReadDeclarations().Select(reference => reference.GetSyntax()).OfType<PropertyDeclarationSyntax>()
                .FirstOrDefault(KeepsAStore) is { } declared
            ? FieldExpressionStrategy.BackingSlot(declared)
            : null;

    /// <summary>
    /// The accessors the compiler writes for an instance property, the one rule both emitters write them
    /// by: over the store of a property that keeps one, a getter that returns it where C# writes no
    /// getter body, and a setter that writes it where C# writes no setter body, written for a property C#
    /// declares get-only too, since C# refuses every write to that one when it compiles and only the
    /// runtime's hydration reaches it (it adopts a member through its setter and skips one with a getter
    /// alone, as it skips a computed property); and the half an override inherits
    /// (<see cref="Inherited"/>), forwarded to <c>super</c>. The accessors C# writes a body for are the
    /// emitter's to lower.
    /// </summary>
    /// <param name="property">The instance property.</param>
    /// <param name="model">The model that can answer about it, or null.</param>
    /// <param name="getterAnnotation">What a getter it writes is annotated with (<c>: T</c>, or nothing).</param>
    /// <param name="valueParameter">The parameter of a setter it writes (<c>value: T</c>, or <c>value</c>).</param>
    /// <param name="annotated">Whether the twin is TypeScript.</param>
    public static IEnumerable<JsClassMember> CompilerAccessors(PropertyDeclarationSyntax property, SemanticModel? model,
        string getterAnnotation, string valueParameter, bool annotated)
    {
        var name = TwinName.Of(property.Identifier.ValueText);
        var accessors = property.AccessorList?.Accessors ?? default;
        var getter = accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
        var setter = accessors.FirstOrDefault(accessor =>
            accessor.IsKind(SyntaxKind.SetAccessorDeclaration) || accessor.IsKind(SyntaxKind.InitAccessorDeclaration));
        var (inheritsGetter, inheritsSetter) = Inherited(property, model);
        var store = JsExpr.ThisMember(FieldExpressionStrategy.BackingSlot(property));
        var inherited = JsExpr.Member(JsExpr.Identifier("super"), name);
        var stored = KeepsAStore(property);

        if (stored && getter is { Body: null, ExpressionBody: null })
            yield return JsClassMember.Getter("", name, getterAnnotation, JsStatement.Return(Answered(property, model, annotated)));
        else if (inheritsGetter)
            yield return JsClassMember.Getter("", name, getterAnnotation, JsStatement.Return(inherited));

        if (stored && setter is null or { Body: null, ExpressionBody: null })
            yield return JsClassMember.Setter("", name, valueParameter,
                JsStatement.Expression(JsExpr.Binary(store, "=", JsExpr.Identifier("value"))));
        else if (inheritsSetter)
            yield return JsClassMember.Setter("", name, valueParameter,
                JsStatement.Expression(JsExpr.Binary(inherited, "=", JsExpr.Identifier("value"))));
    }

    /// <summary>
    /// Whether the store the property <paramref name="declaration"/> is keeps may hold null where the property's type
    /// admits none. C# infers the backing field's nullability from the getter: one that answers for a null field
    /// (<c>get => field ?? "";</c>) makes it nullable, and the property's own code writes null into it with no warning.
    /// </summary>
    public static bool MayHoldNull(SyntaxNode declaration, SemanticModel? model) =>
        declaration is PropertyDeclarationSyntax property && model is not null
        && property.DescendantNodes().OfType<FieldExpressionSyntax>().Any(field => MayBeNull(field, model));

    /// <summary>
    /// The TypeScript type of what <paramref name="declaration"/> keeps, whose own is <paramref name="declared"/>: with the
    /// null C# gives a store (<see cref="MayHoldNull"/>). Declared with the property's type alone, the store refused in the
    /// runtime's <c>tsc</c> a null C# writes (#3028).
    /// </summary>
    public static string TypeOf(SyntaxNode declaration, string declared, SemanticModel? model) =>
        MayHoldNull(declaration, model) ? TypeScriptEmitter.OrNullOf(declared) : declared;

    /// <summary>
    /// What the getter C# writes for <paramref name="property"/> answers, its store, as the property's own type: one that
    /// may hold a null the property does not admit (<c>[field: AllowNull]</c>) is told so with <c>!</c>, in TypeScript.
    /// </summary>
    public static JsExpr Answered(PropertyDeclarationSyntax property, SemanticModel? model, bool annotated)
    {
        var slot = FieldExpressionStrategy.BackingSlot(property);
        return JsExpr.ThisMember(annotated && HoldsMoreThanItsType(property, model) ? slot + "!" : slot);
    }

    /// <summary>
    /// Whether <paramref name="field"/>, read in a property whose store may hold a null its type does not admit, is a value
    /// there: where C#'s flow analysis says so, which sees more than TypeScript's (<c>ArgumentNullException.ThrowIfNull(field)</c>,
    /// <c>field?.Length > 0 ? field : ""</c>, a lambda written after the test), and where the getter answers it.
    /// </summary>
    public static bool IsAValue(FieldExpressionSyntax field, SemanticModel? model) =>
        model is not null && field.FirstAncestorOrSelf<PropertyDeclarationSyntax>() is { } property
        && !field.IsWritten() && !field.Parent.IsKind(SyntaxKind.SuppressNullableWarningExpression)
        && HoldsMoreThanItsType(property, model)
        && (model.GetTypeInfo(field).Nullability.FlowState == NullableFlowState.NotNull || IsAnswered(field));

    private static bool HoldsMoreThanItsType(PropertyDeclarationSyntax property, SemanticModel? model) =>
        MayHoldNull(property, model)
        && model!.GetDeclaredSymbol(property) is IPropertySymbol { Type.NullableAnnotation: not NullableAnnotation.Annotated };

    /// <summary>Whether <paramref name="value"/> is what its getter returns: the expression itself, or a branch of a condition.</summary>
    private static bool IsAnswered(ExpressionSyntax value) => value.Parent switch
    {
        ParenthesizedExpressionSyntax wrapped => IsAnswered(wrapped),
        ConditionalExpressionSyntax branched => branched.Condition != value && IsAnswered(branched),
        ReturnStatementSyntax returned => returned.Ancestors().First(node => node is AccessorDeclarationSyntax
            or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is AccessorDeclarationSyntax,
        ArrowExpressionClauseSyntax arrow => arrow.Parent is PropertyDeclarationSyntax
            or AccessorDeclarationSyntax { RawKind: (int)SyntaxKind.GetAccessorDeclaration },
        _ => false,
    };

    /// <summary>Whether C# takes <paramref name="field"/> for one that may be null: inferred, which its flow analysis says of a
    /// read and of a write alike, or declared, by an attribute on the field. A value type's own type says it.</summary>
    private static bool MayBeNull(FieldExpressionSyntax field, SemanticModel model) =>
        model.GetTypeInfo(field) is { Type.IsValueType: false, Nullability.Annotation: NullableAnnotation.Annotated }
        || model.GetSymbolInfo(field).Symbol is IFieldSymbol { Type.IsValueType: false } kept
            && kept.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "MaybeNullAttribute" or "AllowNullAttribute");

    /// <summary>Whether <paramref name="property"/> or a property it overrides answers <paramref name="has"/>.</summary>
    private static bool Along(IPropertySymbol property, Func<IPropertySymbol, bool> has)
    {
        for (var candidate = property; candidate is not null; candidate = candidate.OverriddenProperty)
            if (has(candidate)) return true;
        return false;
    }
}
