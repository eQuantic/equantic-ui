using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Which members of a component its PARENT hands it, by the twin's names: what says whose the server's
/// data is once the browser's tree changes (#2677, <c>shared/lowering/server-data.ts</c>).
/// <para>
/// A captured primary-constructor parameter, a property or a field other code can set, and a member a
/// constructor or an initializer gives a value made from a parameter. Every other member is the
/// component's own, and a fresh instance's value for it says nothing about who the component is: a field
/// that starts from <c>DateTime.UtcNow</c> differs on every build, and nobody handed it another value.
/// </para>
/// <para>
/// A delegate is left out, since a parent makes a new one on every build, and so is a dependency a
/// constructor takes, which the browser resolves itself (<see cref="CapabilityRule"/>). Where the source
/// cannot be read, a member counts as handed, which keeps the parent's value.
/// </para>
/// </summary>
internal static class HandedMembers
{
    /// <summary>The names, the component's own type first and each app-declared base after it.</summary>
    /// <param name="component">The component the server carries values to.</param>
    /// <param name="carried">The names it carries them by, a captured parameter's among them.</param>
    /// <param name="compilation">The compilation the component is declared in.</param>
    public static IReadOnlyList<string> Of(INamedTypeSymbol component, IReadOnlySet<string> carried, Compilation compilation)
    {
        var handed = new List<string>();
        for (var type = component; type is not null && type.Locations.Any(at => at.IsInSource); type = type.BaseType)
        {
            var declared = type.OriginalDefinition;
            var fed = Fed(declared, compilation);
            foreach (var member in declared.GetMembers())
            {
                if (member.IsStatic) continue;
                switch (member)
                {
                    case IPropertySymbol { IsIndexer: false } property when StoreOf(property) is { } store
                                                                      && property.Type.TypeKind != TypeKind.Delegate:
                        if (IsSetFromOutside(property)
                            || (!CapabilityRule.IsDependency(property.Type) && (fed is null || fed.Contains(property))))
                            handed.Add(store);
                        break;
                    case IFieldSymbol { IsImplicitlyDeclared: false, IsConst: false } field
                        when field.Type.TypeKind != TypeKind.Delegate:
                        if ((!field.IsReadOnly && IsReachable(field.DeclaredAccessibility))
                            || (!CapabilityRule.IsDependency(field.Type) && (fed is null || fed.Contains(field))))
                            handed.Add(field.Name.ToCamelCase());
                        break;
                }
            }

            // A parameter no member reads is no member of the twin, and the manifest names the ones that are.
            foreach (var parameter in PrimaryParameters(declared))
                if (carried.Contains(parameter.Name.ToCamelCase())) handed.Add(parameter.Name.ToCamelCase());
        }

        return handed.Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>
    /// The slot the twin keeps an auto-property's value in, or null for a property that keeps none: the
    /// property's name, or its store's where its accessors read it through <c>field</c>, which is what
    /// the hydration manifest says of one (<c>HydratedMemberKind.BackingField</c>).
    /// </summary>
    private static string? StoreOf(IPropertySymbol property)
    {
        var keeps = property.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(field =>
            field.IsImplicitlyDeclared && SymbolEqualityComparer.Default.Equals(field.AssociatedSymbol, property));
        if (!keeps) return null;
        var guarded = property.ReadDeclarations().Select(reference => reference.GetSyntax())
            .OfType<PropertyDeclarationSyntax>()
            .Any(declaration => declaration.ExpressionBody is not null
                || declaration.AccessorList?.Accessors.Any(a => a.Body is not null || a.ExpressionBody is not null) == true);
        return guarded ? eQuantic.UI.TwinName.BackingSlot(property.Name) : property.Name.ToCamelCase();
    }

    private static bool IsSetFromOutside(IPropertySymbol property) =>
        property.SetMethod is { } setter && IsReachable(setter.DeclaredAccessibility);

    private static bool IsReachable(Accessibility accessibility) =>
        accessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal;

    /// <summary>
    /// The members construction gives a value made from a parameter, or null when it cannot be told: a
    /// source this compilation does not hold, or a constructor that hands its work to a method.
    /// </summary>
    private static HashSet<ISymbol>? Fed(INamedTypeSymbol type, Compilation compilation)
    {
        var fed = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var reference in type.ReadDeclarations())
        {
            if (reference.GetSyntax() is not TypeDeclarationSyntax declaration) continue;
            if (!compilation.ContainsSyntaxTree(declaration.SyntaxTree)) return null;
            var model = compilation.GetSemanticModel(declaration.SyntaxTree);
            foreach (var member in declaration.Members)
            {
                switch (member)
                {
                    case FieldDeclarationSyntax fields:
                        foreach (var variable in fields.Declaration.Variables)
                            if (ReadsAParameter(variable.Initializer?.Value, model) && model.GetDeclaredSymbol(variable) is { } field)
                                fed.Add(field);
                        break;
                    case PropertyDeclarationSyntax { Initializer.Value: { } initial } property:
                        if (ReadsAParameter(initial, model) && model.GetDeclaredSymbol(property) is { } declared) fed.Add(declared);
                        break;
                    case ConstructorDeclarationSyntax { ParameterList.Parameters.Count: > 0 } constructor
                        when !constructor.Modifiers.Any(SyntaxKind.StaticKeyword):
                        if (!Assigned(constructor, type, model, fed)) return null;
                        break;
                }
            }
        }

        return fed;
    }

    /// <summary>
    /// Adds what a constructor assigns from what it was handed, and answers false when it calls a method
    /// of the component, whose assignments are not read here. Inside a statement of its own a value made
    /// from no parameter or local is the component's own; under a condition it may depend on one.
    /// </summary>
    private static bool Assigned(ConstructorDeclarationSyntax constructor, INamedTypeSymbol type, SemanticModel model, HashSet<ISymbol> fed)
    {
        SyntaxNode? body = constructor.Body ?? (SyntaxNode?)constructor.ExpressionBody;
        if (body is null) return true;
        foreach (var node in body.DescendantNodes())
        {
            switch (node)
            {
                case InvocationExpressionSyntax call
                    when model.GetOperation(call) is IInvocationOperation { Instance: IInstanceReferenceOperation }:
                    return false;
                case AssignmentExpressionSyntax assignment:
                    var straight = assignment.Parent == body
                        || (assignment.Parent is ExpressionStatementSyntax statement && statement.Parent == body);
                    if (straight && !ReadsAParameter(assignment.Right, model)) continue;
                    foreach (var target in assignment.Left.DescendantNodesAndSelf())
                        if (model.GetSymbolInfo(target).Symbol is { } assigned and (IFieldSymbol or IPropertySymbol)
                            && SymbolEqualityComparer.Default.Equals(assigned.ContainingType?.OriginalDefinition, type))
                            fed.Add(assigned.OriginalDefinition);
                    break;
            }
        }

        return true;
    }

    /// <summary>Whether <paramref name="value"/> is made from a constructor's parameter, or from a local, which may be.</summary>
    private static bool ReadsAParameter(ExpressionSyntax? value, SemanticModel model) =>
        value is not null && value.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>()
            .Any(name => model.GetSymbolInfo(name).Symbol is ILocalSymbol
                or IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } });

    /// <summary>The primary constructor's parameters.</summary>
    private static IEnumerable<IParameterSymbol> PrimaryParameters(INamedTypeSymbol type) =>
        type.InstanceConstructors
            .Where(constructor => constructor.ReadDeclarations().Any(reference => reference.GetSyntax() is TypeDeclarationSyntax))
            .SelectMany(constructor => constructor.Parameters);
}
