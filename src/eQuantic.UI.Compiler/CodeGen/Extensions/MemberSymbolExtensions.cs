using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>What a member of a type says of itself, whichever kind it is.</summary>
internal static class MemberSymbolExtensions
{
    /// <summary>The member of a base this one overrides, or null.</summary>
    internal static ISymbol? Overridden(this ISymbol member) => member switch
    {
        IPropertySymbol property => property.OverriddenProperty,
        IMethodSymbol method => method.OverriddenMethod,
        IEventSymbol @event => @event.OverriddenEvent,
        _ => null,
    };

    /// <summary>The method that runs where <paramref name="method"/> is called, as its declaration names it: an extension
    /// called on its receiver is the method it was reduced from, a generic one is its open definition, and a partial one, a
    /// partial property's accessor among them, is the half with the body, which alone says what it does.</summary>
    internal static IMethodSymbol WhatRuns(this IMethodSymbol method)
    {
        // The definition first: a constructed method knows no implementation part of its own.
        var declared = (method.ReducedFrom ?? method).OriginalDefinition;
        return declared.PartialImplementationPart ?? declared;
    }

    /// <summary>The type of what a field, a property or a parameter holds.</summary>
    internal static ITypeSymbol? TypeHeld(this ISymbol? holder) => holder switch
    {
        IFieldSymbol field => field.Type,
        IPropertySymbol property => property.Type,
        IParameterSymbol parameter => parameter.Type,
        _ => null,
    };

    /// <summary>The slot the twin keeps what a field, a property or a captured parameter holds in.</summary>
    internal static string TwinSlot(this ISymbol holder) => holder switch
    {
        IParameterSymbol parameter => parameter.HeldSlot(),
        IPropertySymbol property => PropertyStore.SlotOf(property) ?? TwinName.Of(property.Name),
        _ => TwinName.Of(holder.Name),
    };

    /// <summary>The class and the app-declared bases it stands on, read as eqc reads source: a referenced project's too, each
    /// file noted.</summary>
    internal static ComponentChain Chain(this INamedTypeSymbol type, Compilation compilation) =>
        new(type, new BuildSource(compilation));

    /// <summary>The primary constructor's parameters.</summary>
    internal static IEnumerable<IParameterSymbol> PrimaryParameters(this INamedTypeSymbol type) =>
        type.InstanceConstructors
            .Where(constructor => constructor.ReadDeclarations().Any(reference => reference.GetSyntax() is TypeDeclarationSyntax))
            .SelectMany(constructor => constructor.Parameters);

    /// <summary>Every type a namespace or a type declares, its nested ones and those of its namespaces included.</summary>
    internal static IEnumerable<INamedTypeSymbol> TypesWithin(this INamespaceOrTypeSymbol container)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is not INamespaceOrTypeSymbol inner) continue;
            if (inner is INamedTypeSymbol type) yield return type;
            foreach (var nested in inner.TypesWithin()) yield return nested;
        }
    }
}
