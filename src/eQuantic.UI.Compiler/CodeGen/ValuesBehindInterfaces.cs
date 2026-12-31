using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Strategies;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// The mutable structs of a build that answer an interface, those of the projects it references included: what a value of a type
/// parameter held to that interface may be, and whether running a member of it writes that value (#3363). A body generic over
/// the parameter is written once, and names no struct.
/// <para>
/// A member is known by its documentation id, since the interface a library's body names and the one an app's struct answers
/// may be two symbols of one interface, each its compilation's.
/// </para>
/// </summary>
internal static class ValuesBehindInterfaces
{
    private static readonly ConditionalWeakTable<Compilation, ILookup<string, INamedTypeSymbol>> Known = new();
    private static readonly SourceAnswers<string, bool> Written = new(StringComparer.Ordinal);
    private static readonly SourceAnswers<ISymbol, bool> WrittenInABox = new(SymbolEqualityComparer.Default);

    /// <summary>Whether a struct of <paramref name="compilation"/> answers <paramref name="asked"/>, an interface's member, with
    /// one that writes the value it runs on.</summary>
    public static bool Writes(IMethodSymbol asked, Compilation? compilation) =>
        compilation is not null && asked is { IsStatic: false, ContainingType.TypeKind: TypeKind.Interface }
        && Written.Of(IdOf(asked), compilation, (_, within) => Answering(asked, within).Any(answer => WritesItsValue(answer, within)));

    /// <summary>Whether a member of an interface <paramref name="parameter"/> is held to may write its value.</summary>
    public static bool AreWrittenThrough(ITypeParameterSymbol parameter, Compilation? compilation) =>
        InterfacesOf(parameter, []).SelectMany(face => face.GetMembers()).OfType<IMethodSymbol>().Any(member => Writes(member, compilation));

    /// <summary>
    /// Whether the box C# makes of a value of <paramref name="type"/> may be written: a mutable struct, or a nullable one, that answers
    /// some interface with a member that writes it, and a type parameter such a struct may stand for. Whatever interface the value is
    /// boxed as, the box may be cast to that one.
    /// </summary>
    public static bool AreWrittenInABox(ITypeSymbol type, Compilation? compilation) => compilation is not null && type.UnwrapNullable() switch
    {
        ITypeParameterSymbol { IsReferenceType: false } parameter => Known.GetValue(compilation, Read).SelectMany(each => each)
            .Distinct<INamedTypeSymbol>(SymbolEqualityComparer.Default).Any(each => StandsFor(each, parameter) && AreWrittenInABox(each, compilation)),
        INamedTypeSymbol named when ValueCopies.IsMutableValue(named) && !named.IsTupleType =>
            WrittenInABox.Of(named.OriginalDefinition, compilation, static (asked, within) => WritesBehindOne((INamedTypeSymbol)asked, within)),
        _ => false,
    };

    /// <summary>Whether <paramref name="type"/> answers every interface <paramref name="parameter"/> is held to.</summary>
    private static bool StandsFor(INamedTypeSymbol type, ITypeParameterSymbol parameter)
    {
        var faces = type.AllInterfaces.Select(IdOf).ToHashSet(StringComparer.Ordinal);
        return InterfacesOf(parameter, []).All(face => faces.Contains(IdOf(face)));
    }

    private static bool WritesBehindOne(INamedTypeSymbol type, Compilation compilation) =>
        type.AllInterfaces.SelectMany(face => face.GetMembers()).OfType<IMethodSymbol>()
            .Select(type.FindImplementationForInterfaceMember).OfType<IMethodSymbol>()
            .Any(answer => SymbolEqualityComparer.Default.Equals(answer.ContainingType, type) && WritesItsValue(answer, compilation));

    /// <summary>Whether <paramref name="answer"/>, a struct's own member, writes the value it runs on.</summary>
    private static bool WritesItsValue(IMethodSymbol answer, Compilation compilation) =>
        ValueCopies.IsAWriter(answer) || ValueCopies.Mutates(answer, compilation);

    /// <summary>The methods the structs of <paramref name="compilation"/> answer <paramref name="asked"/> with, one an interface
    /// has a body for apart: that runs on a box.</summary>
    public static IEnumerable<IMethodSymbol> Answering(IMethodSymbol asked, Compilation compilation)
    {
        var (contract, id) = (IdOf(asked.ContainingType), IdOf(asked));
        return from type in Known.GetValue(compilation, Read)[contract]
               from face in type.AllInterfaces
               where IdOf(face) == contract
               from member in face.GetMembers(asked.Name)
               where IdOf(member) == id
               let answer = type.FindImplementationForInterfaceMember(member) as IMethodSymbol
               where answer is not null && SymbolEqualityComparer.Default.Equals(answer.ContainingType, type)
               select answer;
    }

    private static ILookup<string, INamedTypeSymbol> Read(Compilation compilation) =>
        compilation.ReferencedCompilations().Prepend(compilation)
            .SelectMany(each => each.Assembly.GlobalNamespace.TypesWithin())
            .Where(ValueCopies.IsMutableValue)
            .SelectMany(type => type.AllInterfaces.Select(IdOf).Distinct().Select(face => (Face: face, Type: type)))
            .ToLookup(pair => pair.Face, pair => pair.Type, StringComparer.Ordinal);

    /// <summary>The interfaces a type parameter is held to, by itself or through another one, and those they extend.</summary>
    private static IEnumerable<INamedTypeSymbol> InterfacesOf(ITypeParameterSymbol parameter, HashSet<ISymbol> seen) =>
        !seen.Add(parameter) ? [] : parameter.ConstraintTypes.SelectMany(constraint => constraint switch
        {
            ITypeParameterSymbol other => InterfacesOf(other, seen),
            INamedTypeSymbol { TypeKind: TypeKind.Interface } face => face.AllInterfaces.Prepend(face),
            _ => [],
        });

    private static string IdOf(ISymbol symbol) => symbol.OriginalDefinition.GetDocumentationCommentId() ?? symbol.ToDisplayString();
}
