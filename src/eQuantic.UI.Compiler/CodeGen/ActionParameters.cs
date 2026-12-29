using System.Reflection;
using Microsoft.CodeAnalysis;
using eQuantic.UI.Compiler.Services;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// Which types a Server Action's parameter may have, as the server's endpoint answers it before it reads an argument: the
/// types of .NET's own on the one list both read (<see cref="ActionTypes"/>), an enum, an array, and a class, a record or a
/// struct, with what each holds where it is a collection. An action that took any other built with no word, and every call a page made of it was refused (#3166).
/// </summary>
internal static class ActionParameters
{
    private const string Token = "System.Threading.CancellationToken";
    private const string Upload = "eQuantic.UI.Primitives.UploadedFile";
    private const string Json = "System.Text.Json.Serialization";

    private static readonly HashSet<string> OfThePlatform = [.. ActionTypes.OfThePlatform.Select(type => type.FullName!)];

    /// <summary>
    /// The type the server refuses in a parameter of <paramref name="type"/>, itself or one it holds, or null where it takes
    /// it. A type of any assembly but the app's own and the base library's is taken here, an <c>ImmutableList</c> and a
    /// <c>JsonElement</c> among them: only the app that runs says which it opted in (<c>UIOptions.AllowServerActionTypesFrom</c>).
    /// So is what never comes as an argument: the request's token, and an uploaded file, which the server binds from its own record
    /// of it.
    /// </summary>
    internal static ITypeSymbol? Refused(ITypeSymbol type) =>
        type.UnwrapNullable() is INamedTypeSymbol named && named.MetadataFullName() is Token or Upload ? null : Read(type);

    /// <summary>Whether <paramref name="type"/> is an uploaded file, which is bound to its owner where it is the action's own
    /// parameter, and refused inside another value.</summary>
    internal static bool IsAnUpload(ITypeSymbol type)
    {
        for (var at = type; at is not null; at = at.BaseType)
            if (at is INamedTypeSymbol named && named.MetadataFullName() == Upload) return true;
        return false;
    }

    /// <summary>Whether <paramref name="refused"/> is a project's interface or abstract class, which says no class to build.</summary>
    internal static bool SaysNoClass(ITypeSymbol refused) => refused.IsAbstract && IsInSource(refused);

    private static ITypeSymbol? Read(ITypeSymbol type)
    {
        switch (type)
        {
            case { TypeKind: TypeKind.Enum or TypeKind.TypeParameter or TypeKind.Error }:
                return null;
            case IArrayTypeSymbol array:
                return Read(array.ElementType);
            case INamedTypeSymbol named when IsOfTheBaseLibrary(named):
                // A tuple's names are the compiler's: what it holds is read off the ValueTuple it is.
                var held = named.TupleUnderlyingType ?? named;
                // Eight type arguments whose last is no tuple are no tuple of eight items, which C# writes with one there.
                return OfThePlatform.Contains(held.MetadataFullName()) && held is not { Name: nameof(ValueTuple), Arity: 8, IsTupleType: false }
                    ? RefusedIn(held)
                    : named;
            default:
                if (type.TypeKind is TypeKind.Interface or TypeKind.Delegate or TypeKind.Dynamic or TypeKind.Pointer or TypeKind.FunctionPointer
                    || type.IsRefLikeType || IsAnUpload(type) || NamesNoneToBuild(type)) return type;
                if (type is not INamedTypeSymbol collection || !Is(collection, SpecialType.System_Collections_IEnumerable)) return null;
                return IsADictionaryOnlyWritten(collection) ? collection : RefusedIn(collection);
        }
    }

    private static ITypeSymbol? RefusedIn(INamedTypeSymbol type) => type.TypeArguments.Select(Read).FirstOrDefault(refused => refused is not null);

    private static bool Is(INamedTypeSymbol type, SpecialType face) => type.AllInterfaces.Any(one => one.SpecialType == face);

    /// <summary>Whether <paramref name="type"/> is a dictionary of .NET's own collections that is not on the list, an
    /// <c>ImmutableDictionary</c> or a <c>ConcurrentDictionary</c>: the wire writes its pairs and reads none back into one.</summary>
    private static bool IsADictionaryOnlyWritten(INamedTypeSymbol type) =>
        type.ContainingNamespace.ToDisplayString().StartsWith("System.Collections", StringComparison.Ordinal)
        && type.AllInterfaces.Any(face => face is { Name: "IDictionary" or "IReadOnlyDictionary", Arity: 2 });

    /// <summary>Whether <paramref name="type"/> is an abstract class of a project's with no converter of its own, so
    /// System.Text.Json has nothing to build an argument as. <c>[JsonDerivedType]</c> does not say it: it reads the class by a
    /// discriminator, and a page writes none. An app may derive an attribute of its own from <c>JsonConverterAttribute</c>.</summary>
    private static bool NamesNoneToBuild(ITypeSymbol type) =>
        type is { IsAbstract: true, TypeKind: TypeKind.Class } && IsInSource(type) && !type.GetAttributes().Any(IsAConverter);

    internal static bool IsAConverter(AttributeData attribute)
    {
        for (var at = attribute.AttributeClass; at is not null; at = at.BaseType)
            if (at.Name == "JsonConverterAttribute" && at.ContainingNamespace.ToDisplayString() == Json) return true;
        return false;
    }

    private static bool IsInSource(ITypeSymbol type) => type.OriginalDefinition.Locations.Any(location => location.IsInSource);

    /// <summary>
    /// Whether <paramref name="type"/> is of .NET's base library, for which the list alone answers. The server asks a type for its
    /// assembly, and never for its namespace: an app's own type declared under <c>Microsoft</c> is the app's. An app compiles
    /// against the reference assemblies, which spread that library over names of their own (a <c>Vector2</c> is in
    /// <c>System.Numerics.Vectors</c> and a <c>ConcurrentQueue</c> in <c>System.Collections.Concurrent</c>), so the .NET eqc runs on is
    /// asked which assembly holds the type when the app runs. A type in source is of a project's, and one a later .NET than this
    /// brought, which it cannot find, is left to the server.
    /// </summary>
    private static bool IsOfTheBaseLibrary(INamedTypeSymbol type) =>
        !IsInSource(type) && type.ContainingAssembly is { } assembly
        && Type.GetType($"{type.MetadataFullName()}, {new AssemblyName { Name = assembly.Name }}", throwOnError: false) is { } running
        && ActionTypes.AnswersFor(running.Assembly);
}
