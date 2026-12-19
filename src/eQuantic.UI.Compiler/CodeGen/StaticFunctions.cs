using System.Reflection;
using System.Reflection.Metadata;
using System.Runtime.CompilerServices;
using eQuantic.UI.Compiler.CodeGen.Extensions;
using eQuantic.UI.Compiler.CodeGen.Ir;
using eQuantic.UI.Compiler.CodeGen.Strategies.Expressions;
using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;

namespace eQuantic.UI.Compiler.CodeGen;

/// <summary>
/// A static class that holds no state crosses as FUNCTIONS (#2196): one module per method, each exporting
/// <c>Class$method</c>, and one per constant, exporting <c>Class$constant</c>, named as a nested type is
/// named by its owner (<c>Owner$Nested</c>). A call to a method imports the function it calls and no other,
/// so a page that calls <c>Button(…)</c> through the declarative surface reaches <c>UI$button</c> alone,
/// where one class made every call reach every factory.
/// <para>
/// What decides it is what the class DECLARES, asked of its symbol: a class qualifies when every member of it
/// is a method, a constant or a nested type. A static field, a property, an event, a static constructor, an
/// operator and a C# 14 extension block each keep it one class: each is state or a member a function cannot
/// be, and the class is the scope its statics share. A constant is no field here, since C# bakes its value
/// into every reader. A generic class keeps its statics per closed type (<see cref="ClosedStatics"/>), which a
/// function has none of, so it stays one class too. The rule reaches every class the build writes a twin of,
/// the SDK's, a referenced project's and the app's own, and no class whose twin is the runtime's own
/// (<c>[RuntimeProvided]</c>, or a vocabulary class written by hand).
/// </para>
/// <para>
/// One predicate for every reader that has to agree about it: the parser that writes the modules, the scan
/// that says which names are modules, and every call, method group and import that reaches one.
/// </para>
/// </summary>
public static class StaticFunctions
{
    private static readonly ConditionalWeakTable<INamedTypeSymbol, object> Answers = new();

    private static readonly object Yes = new();
    private static readonly object No = new();

    /// <summary>Whether <paramref name="type"/> crosses as one function per method and one constant per
    /// <c>const</c>, answered once per symbol: every call of the build asks.</summary>
    public static bool CrossesAsFunctions(this INamedTypeSymbol? type)
    {
        if (type is null) return false;
        var definition = type.OriginalDefinition;
        if (Answers.TryGetValue(definition, out var known)) return ReferenceEquals(known, Yes);
        var answer = Declares(definition) ? Yes : No;
        Answers.AddOrUpdate(definition, answer);
        return ReferenceEquals(answer, Yes);
    }

    private static bool Declares(INamedTypeSymbol type)
    {
        if (type is not { IsStatic: true, TypeKind: TypeKind.Class, Arity: 0, IsExtension: false }) return false;
        // A type declared in a generic one is generic too, with none of its own parameters.
        for (var owner = type.ContainingType; owner is not null; owner = owner.ContainingType)
            if (owner.IsGenericType) return false;
        // The twin is written by eqc and is a module of its own: never one the runtime holds by hand
        // ([RuntimeProvided], a vocabulary class), never one that stays on the server.
        if (!ObjectCreationStrategy.TwinIsWritten(type)
            || type.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "RuntimeProvidedAttribute" or "RuntimeProvided")
            || PlainClassModule.NeverCrosses(type))
            return false;
        // A class read from an assembly shows only its public members, whatever the compilation imports, and a
        // private static field is exactly the state that keeps a class whole: the assembly itself is read there,
        // so a class answers the same where it is source and where it is a reference (#2196).
        return HoldsOnlyFunctions(type) && (type.Locations.Any(location => location.IsInSource) || HoldsOnlyFunctionsInMetadata(type))
            && !NamesOneFileTwice(type);
    }

    /// <summary>
    /// Whether two members the class declares would write modules whose names a disk that ignores case holds as one
    /// (#2243): a function's module is named <c>Owner$member</c> camel-cased and a nested type's <c>Owner$Nested</c>, so a
    /// nested type <c>Net</c> beside a method <c>net</c>, which C# tells apart, wrote <c>Owner$Net.ts</c> and
    /// <c>Owner$net.ts</c>, one file on the disks of macOS and Windows. Such a class stays one class, whose module is its
    /// own name and its nested types' theirs.
    /// <para>
    /// The answer is read from every member the class declares, the private ones too, and from the assembly where the
    /// class is read from one, as <see cref="HoldsOnlyFunctionsInMetadata"/> reads it: the runtime's modules are written
    /// from the source, where a private member is in sight, and an app reads the same class from its assembly, which
    /// shows only what is public. Both answer from the same names by the same rule (<see cref="Collides"/>).
    /// </para>
    /// </summary>
    private static bool NamesOneFileTwice(INamedTypeSymbol type) =>
        Collides(type.Locations.Any(location => location.IsInSource) ? DeclaredBy(type) : DeclaredInMetadata(type) ?? DeclaredBy(type));

    /// <summary>
    /// Whether two of <paramref name="members"/> name one module on a disk that ignores case: a function's module is its
    /// twin name, a constant's its slot, which moves past a function of its name or a constant whose casing it shares
    /// as <c>FieldSlotExtensions</c> moves it (a constant <c>Net</c> beside a method <c>net</c> is <c>Owner$net$</c>),
    /// and a nested type's its own name. The overloads of one method share its name, and are one member here. A nested
    /// type counts even where it crosses as functions itself and writes no module of that name, which keeps such a class
    /// whole where it need not be, never the other way.
    /// </summary>
    private static bool Collides(IReadOnlyList<(string Name, Declared Kind)> members)
    {
        var functions = members.Where(member => member.Kind == Declared.Function)
            .Select(member => TwinName.Of(member.Name)).ToHashSet(StringComparer.Ordinal);
        string Module((string Name, Declared Kind) member)
        {
            var twin = TwinName.Of(member.Name);
            return member.Kind switch
            {
                Declared.Function => twin,
                Declared.Constant when functions.Contains(twin)
                    || (member.Name != twin && members.Any(other => other.Kind == Declared.Constant && other.Name == twin)) => twin + "$",
                Declared.Constant => twin,
                _ => member.Name,
            };
        }
        return members.GroupBy(Module, StringComparer.OrdinalIgnoreCase)
            .Any(module => module.Select(member => member.Name).Distinct(StringComparer.Ordinal).Count() > 1);
    }

    /// <summary>What a class declares in source: its methods, its constants and its nested types, private ones
    /// included.</summary>
    private static IReadOnlyList<(string Name, Declared Kind)> DeclaredBy(INamedTypeSymbol type) =>
        type.GetMembers().Where(member => !member.IsImplicitlyDeclared)
            .Select(member => member switch
            {
                IMethodSymbol { MethodKind: MethodKind.Ordinary } method => (Name: method.Name, Kind: Declared.Function),
                IFieldSymbol { IsConst: true } constant => (Name: constant.Name, Kind: Declared.Constant),
                INamedTypeSymbol nested => (Name: nested.Name, Kind: Declared.Nested),
                _ => (Name: "", Kind: Declared.Nothing),
            })
            .Where(member => member.Kind != Declared.Nothing)
            .ToList();

    /// <summary>What the assembly a class is read from declares in it, every member there is, the private ones too;
    /// null where the assembly cannot be read. A name the compiler gives its own members holds no C# name.</summary>
    private static IReadOnlyList<(string Name, Declared Kind)>? DeclaredInMetadata(INamedTypeSymbol type)
    {
        if (DefinitionOf(type) is not var (reader, definition)) return null;
        bool Written(StringHandle name) => !reader.GetString(name).StartsWith('<');
        var members = new List<(string Name, Declared Kind)>();
        foreach (var handle in definition.GetMethods())
            if (reader.GetMethodDefinition(handle) is var method && !method.Attributes.HasFlag(MethodAttributes.SpecialName) && Written(method.Name))
                members.Add((reader.GetString(method.Name), Declared.Function));
        foreach (var handle in definition.GetFields())
            if (reader.GetFieldDefinition(handle) is var field && field.Attributes.HasFlag(FieldAttributes.Literal) && Written(field.Name))
                members.Add((reader.GetString(field.Name), Declared.Constant));
        foreach (var handle in definition.GetNestedTypes())
            if (reader.GetTypeDefinition(handle) is var nested && Written(nested.Name))
                members.Add((reader.GetString(nested.Name).Split('`')[0], Declared.Nested));
        return members;
    }

    private enum Declared { Nothing, Function, Constant, Nested }

    /// <summary>The definition of <paramref name="type"/> in the assembly it is read from, by its namespace and the chain
    /// of the types that contain it; null where the assembly cannot be read or does not hold it.</summary>
    private static (MetadataReader Reader, TypeDefinition Definition)? DefinitionOf(INamedTypeSymbol type)
    {
        if (type.ContainingModule?.GetMetadata() is not { } module) return null;
        var reader = module.GetMetadataReader();
        var owners = new Stack<string>();
        for (var at = type; at is not null; at = at.ContainingType) owners.Push(at.MetadataName);
        var space = type.ContainingNamespace is { IsGlobalNamespace: false } containing ? containing.ToDisplayString() : "";
        var outer = owners.Pop();
        var found = reader.TypeDefinitions.Select(handle => (Handle: handle, Definition: reader.GetTypeDefinition(handle)))
            .Where(each => reader.GetString(each.Definition.Namespace) == space && reader.GetString(each.Definition.Name) == outer)
            .Select(each => each.Handle)
            .FirstOrDefault();
        if (found.IsNil) return null;
        var definition = reader.GetTypeDefinition(found);
        while (owners.Count > 0)
        {
            var name = owners.Pop();
            var nested = definition.GetNestedTypes()
                .FirstOrDefault(handle => reader.GetString(reader.GetTypeDefinition(handle).Name) == name);
            if (nested.IsNil) return null;
            definition = reader.GetTypeDefinition(nested);
        }
        return (reader, definition);
    }

    /// <summary>Whether every member the SYMBOL shows is a method, a constant or a nested type.</summary>
    private static bool HoldsOnlyFunctions(INamedTypeSymbol type)
    {
        foreach (var member in type.GetMembers())
        {
            var admitted = member switch
            {
                IMethodSymbol method => method.MethodKind == MethodKind.Ordinary,
                IFieldSymbol field => field.IsConst,
                INamedTypeSymbol nested => !nested.IsExtension,
                _ => false,
            };
            if (!admitted && !member.IsImplicitlyDeclared) return false;
        }
        return true;
    }

    /// <summary>
    /// Whether the assembly a class is read from declares nothing but methods, constants and nested types in it, every
    /// member there is, the private ones too: a field that is no constant, a static constructor, a property, an event
    /// or an operator each keep it one class. A name the compiler gives its own members (<c>&lt;&gt;c</c>, a local
    /// function's) holds no C# name, and is nothing the author declared. True where the assembly cannot be read, and
    /// the symbol's members then answer for it.
    /// </summary>
    private static bool HoldsOnlyFunctionsInMetadata(INamedTypeSymbol type)
    {
        if (DefinitionOf(type) is not var (reader, definition)) return true;
        bool Written(StringHandle name) => !reader.GetString(name).StartsWith('<');
        return definition.GetFields().All(handle =>
                   reader.GetFieldDefinition(handle) is var field
                   && (field.Attributes.HasFlag(FieldAttributes.Literal) || !Written(field.Name)))
               && definition.GetMethods().All(handle =>
                   reader.GetMethodDefinition(handle) is var method
                   && (!method.Attributes.HasFlag(MethodAttributes.SpecialName) || !Written(method.Name)))
               && definition.GetProperties().Count == 0
               && definition.GetEvents().Count == 0;
    }

    /// <summary>Whether <paramref name="member"/> is one a function stands for: a method or a constant of a
    /// class that crosses as functions, which no <c>[ServerOnly]</c> mark keeps on the server.</summary>
    internal static bool HasFunction(this ISymbol? member) =>
        member switch
        {
            IMethodSymbol { MethodKind: MethodKind.Ordinary, IsStatic: true } method =>
                method.ContainingType.CrossesAsFunctions() && !PlainClassModule.IsServerOnly(method),
            IFieldSymbol { IsConst: true } constant => constant.ContainingType.CrossesAsFunctions(),
            _ => false,
        };

    /// <summary>
    /// Whether <paramref name="member"/> is a function where the build writes this call: where the host handed the
    /// project's compilation, or the member is a class of a library, whose twin the runtime ships as functions. A class
    /// of source in a host with no such compilation is judged from one file's model, which cannot see the other files
    /// that declare the class, nor the files that call it: the parser and the call would each answer from what they
    /// see, so such a host keeps every class whole, as it always has.
    /// </summary>
    internal static bool HasFunction(this ISymbol? member, ConversionContext context) =>
        member.HasFunction()
        && (context.HasProjectCompilation || !member!.ContainingType.Locations.Any(location => location.IsInSource));

    /// <summary>The name <paramref name="member"/>'s function is exported under, which is its module's: its
    /// class's twin name, a <c>$</c> and the name the member holds on a twin (<c>UI$button</c>,
    /// <c>Section$Copy$title</c>).</summary>
    internal static string FunctionName(this ISymbol member) =>
        TwinName.OfNested(member.ContainingType.TwinTypeName(),
            member is IMethodSymbol method ? TwinMethodName.Of(method) : member.MemberTwinName());

    /// <summary>
    /// The name of <paramref name="member"/>'s function as a read of it writes it, imported: a write of the
    /// function on record (#830), and its name among the ones its module imports, from the runtime where the
    /// class is the runtime's and from a sibling module otherwise. The one place a call, a method group and a
    /// constant read reach a function from, so each imports what it names.
    /// </summary>
    internal static JsExpr Reach(this ISymbol member, ConversionContext context)
    {
        var name = member.FunctionName();
        var home = member.ContainingType;
        context.WrittenTwins.WroteFunction(home, name);
        (home.IsRuntimeProvided() ? context.UsedRuntimeTypes : context.UsedAppTypes).Add(name);
        return JsExpr.Identifier(name);
    }

    /// <summary>The function <paramref name="method"/> is when its class crosses as functions, reached as
    /// <see cref="Reach"/> says; null for every other method.</summary>
    internal static JsExpr? Function(this IMethodSymbol? method, ConversionContext context) =>
        (method?.ReducedFrom ?? method).HasFunction(context) ? (method!.ReducedFrom ?? method).Reach(context) : null;
}
