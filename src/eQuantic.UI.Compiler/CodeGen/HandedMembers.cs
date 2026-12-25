using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Which members of a component its PARENT hands it, by the twin's names: what says whose the server's
/// data is once the browser's tree changes (#2677, <c>shared/lowering/server-data.ts</c>).
/// <para>
/// A captured primary-constructor parameter, a property or a field other code can set, and a member
/// construction gives a value made from an argument (<see cref="ConstructionReads"/>). Every other member
/// is the component's own, and a fresh instance's value for it says nothing about who the component is: a
/// field that starts from <c>DateTime.UtcNow</c> differs on every build, and nobody handed it another value.
/// A member the server loads over such a start is its own too, one other code can set included, and one of a
/// type whose construction cannot be followed.
/// </para>
/// <para>
/// One the server's code writes besides (<see cref="ServerWrites"/>) is handed and loaded: the parent's new
/// value for it wins, and the document's says what was loaded, so it does not say whose the data is.
/// </para>
/// <para>
/// A delegate is left out, since a parent makes a new one on every build, and so is a value of an interface
/// a constructor takes, which no payload carries (<see cref="CapabilityRule.IsCapability"/>): a service, which
/// the browser resolves itself, and one the author passes (<c>[NotAService]</c>), which a parent makes anew as
/// it does a delegate. Where the source cannot be read, a member counts as handed, which keeps the parent's value.
/// </para>
/// </summary>
internal static class HandedMembers
{
    /// <summary>The members, the component's own type first and each app-declared base after it.</summary>
    /// <param name="component">The component the server carries values to.</param>
    /// <param name="carried">The names it carries them by, a captured parameter's among them.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public static IReadOnlyList<HandedMember> Of(INamedTypeSymbol component, IReadOnlySet<string> carried, Compilation compilation)
    {
        var chain = new ComponentChain(component);
        var construction = new ConstructionReads(chain, compilation);
        var server = new ServerWrites(chain, compilation);
        var handed = new List<HandedMember>();
        foreach (var declared in chain.Types)
        {
            foreach (var member in declared.GetMembers())
            {
                if (member.IsStatic) continue;
                switch (member)
                {
                    case IPropertySymbol { IsIndexer: false } property when StoreOf(property) is { } store
                                                                      && property.Type.TypeKind != TypeKind.Delegate:
                        if (IsHanded(property, property.Type, IsSetFromOutside(property))) Add(store, property);
                        break;
                    case IFieldSymbol { IsImplicitlyDeclared: false, IsConst: false } field
                        when field.Type.TypeKind != TypeKind.Delegate:
                        if (IsHanded(field, field.Type, !field.IsReadOnly && IsReachable(field.DeclaredAccessibility)))
                            Add(field.Name.ToCamelCase(), field);
                        break;
                }
            }

            // A parameter no member reads is no member of the twin, and the manifest names the ones that are.
            foreach (var parameter in PrimaryParameters(declared))
                if (carried.Contains(parameter.HeldSlot())) Add(parameter.HeldSlot(), parameter);
        }

        return handed.GroupBy(member => member.Name, StringComparer.Ordinal)
            .Select(same => new HandedMember(same.Key, same.Any(member => member.IsLoaded)))
            .ToList();

        void Add(string name, ISymbol member) => handed.Add(new HandedMember(name, server.MayWrite(member)));

        bool IsHanded(ISymbol member, ITypeSymbol type, bool settable) =>
            !(construction.StartsAnew(member) && server.Writes(member))
            && (settable || (!CapabilityRule.IsCapability(type) && construction.IsFed(member)));
    }

    /// <summary>
    /// The slot the twin keeps a property's value in, or null for a property that keeps none: the
    /// property's name, or its store's where its accessors read it through <c>field</c> or a derived type can
    /// override it, which is what the hydration manifest says of one (<c>HydratedMemberKind.BackingField</c>).
    /// An override has a store of its own, whose slot names its type (<see cref="PropertyStore"/>).
    /// </summary>
    internal static string? StoreOf(IPropertySymbol property)
    {
        var keeps = property.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(field =>
            field.IsImplicitlyDeclared && SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property));
        if (!keeps) return null;
        var guarded = property.IsVirtual || property.IsOverride || property.ReadDeclarations().Select(reference => reference.GetSyntax())
            .OfType<PropertyDeclarationSyntax>()
            .Any(declaration => declaration.ExpressionBody is not null
                || declaration.AccessorList?.Accessors.Any(a => a.Body is not null || a.ExpressionBody is not null) == true);
        return guarded
            ? eQuantic.UI.TwinName.BackingSlot(property.Name, property.IsOverride ? property.ContainingType.TwinTypeName() : null)
            : property.Name.ToCamelCase();
    }

    /// <summary>Whether code outside the component can set <paramref name="property"/>, in an initializer included.</summary>
    internal static bool IsSetFromOutside(IPropertySymbol property) =>
        property.SetMethod is { } setter && IsReachable(setter.DeclaredAccessibility);

    private static bool IsReachable(Accessibility accessibility) =>
        accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

    /// <summary>The primary constructor's parameters.</summary>
    private static IEnumerable<IParameterSymbol> PrimaryParameters(INamedTypeSymbol type) =>
        type.InstanceConstructors
            .Where(constructor => constructor.ReadDeclarations().Any(reference => reference.GetSyntax() is TypeDeclarationSyntax))
            .SelectMany(constructor => constructor.Parameters);
}
