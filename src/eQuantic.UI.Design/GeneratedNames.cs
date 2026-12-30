using eQuantic.UI.Compiler.Services;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Design;

/// <summary>
/// What the libraries of an app hold in their assemblies and write in none of their files: what their source generators write, which
/// run in a library's build and nowhere the editor reads (#3308). A generator writes types of its own and the other half of a partial one, so
/// what the assembly has more of a type written whole is what its file has lost since the build. Read once, of the libraries as they were
/// when the app was opened, so a name one of them has lost since is no generator's either.
/// </summary>
internal sealed class GeneratedNames
{
    /// <summary>What an extension method is a member of: whatever it is called on.</summary>
    private const string Anything = "";

    /// <summary>Each name a generator writes, with the full name of every type, or namespace, it writes one in.</summary>
    private readonly Dictionary<string, HashSet<string>> _names = new(StringComparer.Ordinal);
    private readonly HashSet<string> _types = new(StringComparer.Ordinal);

    /// <param name="libraries">Each project the app references, with the compilation of its source.</param>
    /// <param name="mayReference">Whether an assembly may be read.</param>
    public GeneratedNames(IReadOnlyDictionary<ReferencedProject, Compilation> libraries, Func<string, bool> mayReference)
    {
        foreach (var (project, sources) in libraries)
        {
            if (AssemblyOf(project, mayReference) is not { } assembly) continue;
            var whole = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var (name, _, member) in Members(sources.Assembly.GlobalNamespace, "")) whole[name] = member is INamedTypeSymbol type && !IsPartial(type);
            foreach (var (name, owner, member) in Members(assembly.GlobalNamespace, ""))
            {
                if (whole.ContainsKey(name) || IsWhole(owner)) continue;
                var simple = name[(name.LastIndexOf('.') + 1)..].Split('`')[0];
                if (!_names.TryGetValue(simple, out var owners)) _names[simple] = owners = new HashSet<string>(StringComparer.Ordinal);
                owners.Add(member is IMethodSymbol { IsExtensionMethod: true } or { ContainingSymbol: INamedTypeSymbol { IsExtension: true } } ? Anything : owner);
                _types.Add(owner);
            }

            // Of the innermost holder a file declares: what a type written whole has lost took its own members with it.
            bool IsWhole(string holder)
            {
                for (var at = holder; at.Length > 0; at = at[..Math.Max(at.LastIndexOf('.'), 0)])
                    if (whole.TryGetValue(at, out var known)) return known;
                return false;
            }
        }
    }

    /// <summary>Whether every name the libraries' assemblies hold is in their files.</summary>
    public bool IsEmpty => _names.Count == 0;

    /// <summary>Whether a generator writes something of this name, in <paramref name="type"/> or in what it takes its members from where that is
    /// known.</summary>
    public bool Hold(string name, INamedTypeSymbol? type) => _names.TryGetValue(name, out var owners)
        && (type is null || owners.Contains(Anything) || type.AllInterfaces.Concat(Bases(type)).Any(each => owners.Contains(FullName(each))));

    /// <summary>Whether a generator writes members of <paramref name="type"/>, whose other half is in a file.</summary>
    public bool Complete(INamedTypeSymbol type) => _types.Contains(FullName(type));

    private static IEnumerable<INamedTypeSymbol> Bases(INamedTypeSymbol type)
    {
        for (var each = type; each is not null; each = each.BaseType) yield return each;
    }

    private static string FullName(INamedTypeSymbol type)
    {
        var name = type.MetadataName;
        for (var owner = type.ContainingType; owner is not null; owner = owner.ContainingType) name = $"{owner.MetadataName}.{name}";
        return type.ContainingNamespace.IsGlobalNamespace ? name : $"{type.ContainingNamespace.ToDisplayString()}.{name}";
    }

    /// <summary>The assembly the project's build wrote, its private members too. The reference list names the one other projects compile
    /// over, which leaves those out, in a folder below it.</summary>
    private static IAssemblySymbol? AssemblyOf(ReferencedProject project, Func<string, bool> mayReference)
    {
        var listed = project.AssemblyPath;
        var above = Path.GetDirectoryName(listed) is { } folder && string.Equals(Path.GetFileName(folder), "ref", StringComparison.OrdinalIgnoreCase)
            ? Path.Combine(Path.GetDirectoryName(folder)!, Path.GetFileName(listed))
            : listed;
        try
        {
            var reference = MetadataReference.CreateFromFile(mayReference(above) && File.Exists(above) ? above : listed);
            return CSharpCompilation.Create("Names", references: [reference],
                options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, metadataImportOptions: MetadataImportOptions.All))
                .GetAssemblyOrModuleSymbol(reference) as IAssemblySymbol;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or BadImageFormatException)
        {
            return null;
        }
    }

    private static bool IsPartial(INamedTypeSymbol type) => type.DeclaringSyntaxReferences.Any(declaration =>
        declaration.GetSyntax() is BaseTypeDeclarationSyntax written && written.Modifiers.Any(SyntaxKind.PartialKeyword));

    /// <summary>Each namespace, type and member below <paramref name="within"/> that a file could name, by its full name, and what holds it.</summary>
    private static IEnumerable<(string Name, string Owner, ISymbol Member)> Members(INamespaceOrTypeSymbol within, string owner)
    {
        foreach (var member in within.GetMembers())
        {
            // An extension block's members are the class's, however each compiler that wrote the assembly keeps them.
            if (member is INamedTypeSymbol { IsExtension: true } block)
            {
                foreach (var held in Members(block, owner)) yield return held;
                continue;
            }
            if (!IsNamed(member)) continue;
            var name = owner.Length == 0 ? member.MetadataName : $"{owner}.{member.MetadataName}";
            yield return (name, owner, member);
            if (member is not INamespaceOrTypeSymbol holder) continue;
            foreach (var held in Members(holder, name)) yield return held;
        }
    }

    /// <summary>Whether a file can name <paramref name="member"/>, and one does: C#'s own names hold a character no name has, an accessor is
    /// its property's, and a partial member with no body is what its generator writes one for.</summary>
    private static bool IsNamed(ISymbol member) => !member.MetadataName.Contains('<', StringComparison.Ordinal) && member switch
    {
        IMethodSymbol method => method.MethodKind is not (MethodKind.Constructor or MethodKind.StaticConstructor or MethodKind.Destructor)
            && method.AssociatedSymbol is null && !(method.IsPartialDefinition && method.PartialImplementationPart is null),
        IPropertySymbol property => !(property.IsPartialDefinition && property.PartialImplementationPart is null),
        IEventSymbol @event => !(@event.IsPartialDefinition && @event.PartialImplementationPart is null),
        INamedTypeSymbol type => !type.GetAttributes().Any(attribute => attribute.AttributeClass is { Name: "CompilerGeneratedAttribute" }),
        IFieldSymbol field => field.AssociatedSymbol is null && field.MetadataName != "value__",
        _ => true,
    };
}
