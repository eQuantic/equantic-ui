using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Models;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The members of a component its twin's constructor starts itself, in the order C# starts them (#2772). C# holds a
/// primary constructor's parameters first, then runs every initializer as they are written, a field's and a property's
/// alike, and only then the base's constructor and the body.
/// <para>
/// A component's twin writes a field's initializer on the class, which JavaScript runs as soon as <c>super()</c> returns,
/// and a property's in the constructor. That is C#'s order wherever nothing tells the two apart, and most components are
/// so. Where something does, the class only declares the member and the constructor starts it: an initializer that reads a
/// parameter, which the constructor had not stored yet; two kinds of member whose initializers run code, where a
/// property's ran after a field's written below it; and a base of the app's or a library's own, whose constructor ran
/// first. What that constructor wrote to one of them, through a member the derived type supplies, stands.
/// </para>
/// </summary>
internal static class ComponentInitializers
{
    /// <summary>One member: the slot the instance holds it in, its declared type, what declares it, and whether
    /// starting it can do anything but read a value.</summary>
    internal readonly record struct Member(string Slot, TypeSyntax Type, SyntaxNode Declaration, bool RunsCode);

    private enum Kind { Field, Property, GuardedStore }

    /// <summary>Whether <paramref name="component"/> derives from a component other than the framework's own bases,
    /// whose constructor runs code an initializer runs before.</summary>
    public static bool OverABaseOfItsOwn(TypeDeclarationSyntax component, SemanticModel? model) =>
        model?.GetDeclaredSymbol(component) is INamedTypeSymbol { BaseType: { } declared }
        && declared.IsUiComponent()
        && declared.BaseType is { } above && above.IsUiComponent()
        && above.ResolveComponentBase() == declared.ResolveComponentBase();

    /// <summary>The members the constructor starts, in the order they are written; none where the class alone starts
    /// each as C# does, and every one of them, whatever it starts as, where <paramref name="each"/> says so: where they are handed
    /// to a base's constructor (<see cref="HandedStarts"/>), or the twin has several (<see cref="ComponentConstructors"/>).</summary>
    public static IReadOnlyList<Member> InOrder(ComponentDefinition component, SemanticModel? model, bool each)
    {
        if (component.ClassSyntax is not { } type) return [];
        var members = Members(component, type, model).ToList();
        if (each) return members.Select(entry => entry.Member).ToList();
        var running = members.Where(entry => entry.Member.RunsCode).ToList();
        var ordered = running.Count > 0
            && (OverABaseOfItsOwn(type, model)
                || running.Any(entry => ReadsAParameter(entry.Member.Declaration, type, model))
                || running.Select(entry => entry.Kind).Distinct().Count() > 1);
        return ordered ? running.Select(entry => entry.Member).ToList() : [];
    }

    private static IEnumerable<(Member Member, Kind Kind)> Members(ComponentDefinition component,
        TypeDeclarationSyntax type, SemanticModel? model)
    {
        var properties = component.Properties.Where(property => !property.IsStatic).Select(property => property.Node).ToHashSet();
        foreach (var member in type.TwinMembers())
        {
            if (member.Modifiers.Any(SyntaxKind.StaticKeyword) || member.Modifiers.Any(SyntaxKind.ConstKeyword)) continue;
            switch (member)
            {
                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                        yield return (new(variable.SlotOf(model), field.Declaration.Type, variable, RunsCode(variable.Initializer, model)),
                            Kind.Field);
                    break;
                case PropertyDeclarationSyntax property
                    when properties.Contains(property) && PropertyStore.SlotOf(property) is { } slot:
                    yield return (new(slot, property.Type, property, RunsCode(property.StartValue(), model)),
                        PropertyStore.KeepsAStore(property) ? Kind.GuardedStore : Kind.Property);
                    break;
            }
        }
    }

    private static bool RunsCode(EqualsValueClauseSyntax? initializer, SemanticModel? model) =>
        initializer is not null && !TypeInitializer.IsConstant(initializer, model);

    /// <summary>Whether an initializer reads a parameter of the primary constructor, asked of the model, and of the
    /// names where there is none.</summary>
    private static bool ReadsAParameter(SyntaxNode declaration, TypeDeclarationSyntax type, SemanticModel? model)
    {
        if (type.ParameterList is not { Parameters: { Count: > 0 } parameters }) return false;
        var initializer = declaration switch
        {
            VariableDeclaratorSyntax variable => variable.Initializer,
            PropertyDeclarationSyntax property => property.StartValue(),
            _ => null,
        };
        var names = parameters.Select(parameter => parameter.Identifier.ValueText).ToHashSet(StringComparer.Ordinal);
        return initializer?.DescendantNodes().OfType<IdentifierNameSyntax>().Any(identifier =>
            names.Contains(identifier.Identifier.ValueText)
            && (model is null || model.GetSymbolInfo(identifier).Symbol.IsPrimaryConstructorParameter())) == true;
    }
}
