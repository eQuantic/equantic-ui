using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI;

/// <summary>
/// Which members of a component its PARENT hands it, by the twin's names: what says whose the server's
/// data is once the browser's tree changes (#2677, <c>shared/lowering/server-data.ts</c>).
/// eqc writes them on the twin, and the source generator in the hydration manifest
/// (<c>HandedMemberAttribute</c>), where a component test reads them (#2726). Both link this one rule.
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
    /// <param name="carried">The names of what the twin holds, by which a primary constructor's parameter that a member
    /// reads is told from one that only construction reads. A hand of the host is held and never crosses.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    /// <param name="declarationsOf">How the source of a symbol is read (<see cref="ComponentChain"/>).</param>
    public static IReadOnlyList<HandedMember> Of(INamedTypeSymbol component, ICollection<string> carried, Compilation compilation,
        Func<ISymbol, IEnumerable<SyntaxReference>> declarationsOf)
    {
        var chain = new ComponentChain(component, declarationsOf);
        var construction = new ConstructionReads(chain, compilation);
        var server = new ServerWrites(chain, compilation);
        var handed = new List<(string Name, ISymbol Member)>();
        foreach (var declared in chain.Types)
        {
            foreach (var member in declared.GetMembers())
            {
                if (member.IsStatic) continue;
                switch (member)
                {
                    case IPropertySymbol { IsIndexer: false } property when chain.StoreOf(property) is { } store
                                                                      && property.Type.TypeKind != TypeKind.Delegate:
                        if (IsHanded(property, property.Type, IsSetFromOutside(property))) Add(store, property);
                        break;
                    case IFieldSymbol { IsImplicitlyDeclared: false, IsConst: false } field
                        when field.Type.TypeKind != TypeKind.Delegate:
                        if (IsHanded(field, field.Type, !field.IsReadOnly && IsReachable(field.DeclaredAccessibility)))
                            Add(TwinName.Of(field.Name), field);
                        break;
                }
            }

            // A parameter no member reads is no member of the twin, and the manifest names the ones that are.
            foreach (var parameter in PrimaryParameters(declared, chain))
                if (carried.Contains(TwinName.Of(parameter.Name))) Add(TwinName.Of(parameter.Name), parameter);
        }

        return handed.GroupBy(member => member.Name, StringComparer.Ordinal)
            .Select(same => new HandedMember(same.Key, same.Any(member => server.MayWrite(member.Member)), same.Select(member => member.Member).ToList()))
            .ToList();

        void Add(string name, ISymbol member) => handed.Add((name, member));

        bool IsHanded(ISymbol member, ITypeSymbol type, bool settable) =>
            !(construction.StartsAnew(member) && server.Writes(member))
            && (settable || (!CapabilityRule.IsCapability(type) && construction.IsFed(member)));
    }

    /// <summary>Whether code outside the component can set <paramref name="property"/>, in an initializer included.</summary>
    internal static bool IsSetFromOutside(IPropertySymbol property) =>
        property.SetMethod is { } setter && IsReachable(setter.DeclaredAccessibility);

    private static bool IsReachable(Accessibility accessibility) =>
        accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

    /// <summary>The primary constructor's parameters.</summary>
    private static IEnumerable<IParameterSymbol> PrimaryParameters(INamedTypeSymbol type, ComponentChain chain) =>
        type.InstanceConstructors
            .Where(constructor => chain.DeclarationsOf(constructor).Any(reference => reference.GetSyntax() is TypeDeclarationSyntax))
            .SelectMany(constructor => constructor.Parameters);
}
