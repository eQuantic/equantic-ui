using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Compiler.CodeGen.Extensions;

/// <summary>
/// Questions about a compilation that reach the projects it references as compilations. A symbol's
/// declaring tree used to be a tree of the compilation that bound the symbol, always. A type of a
/// referenced project is declared in that project's compilation, and asking the app's for the model
/// of its file throws <see cref="ArgumentException"/> (#624).
/// </summary>
internal static class CompilationExtensions
{
    /// <summary>
    /// The semantic model of <paramref name="tree"/> from the compilation that holds it: this one, or
    /// one it references as a compilation, directly or through another. Null when none holds it, which
    /// is a tree a caller has no model for and must read as written.
    /// </summary>
    public static SemanticModel? ModelOf(this Compilation compilation, SyntaxTree tree)
    {
        // A tree reached for its model is a tree read, whatever reached it (#1281).
        Services.SourceReads.Note(tree);
        if (compilation.ContainsSyntaxTree(tree)) return compilation.GetSemanticModel(tree);
        foreach (var referenced in compilation.ReferencedCompilations())
            if (referenced.ContainsSyntaxTree(tree))
                return referenced.GetSemanticModel(tree);
        return null;
    }

    private static readonly ConditionalWeakTable<Compilation, StrongBox<bool>> NamedLikeTheRuntime = new();

    /// <summary>
    /// Whether a class or a struct of this compilation, or of a project it references, whose twin eqc
    /// writes, takes the name of a type the runtime carries: the app's own <c>Text</c> beside the
    /// vocabulary's. Asked once a compilation before any module is walked for the two in one module
    /// (#1777), so a build whose types share no name with the runtime's walks nothing for it. The SDK's
    /// own assemblies, compiled into the runtime, declare the runtime's types and are none of these.
    /// </summary>
    public static bool DeclaresATypeNamedLikeTheRuntimes(this Compilation compilation) =>
        NamedLikeTheRuntime.GetValue(compilation, static c => new StrongBox<bool>(NamesLikeTheRuntime(c))).Value;

    private static bool NamesLikeTheRuntime(Compilation compilation)
    {
        var runtime = new HashSet<string>(StringComparer.Ordinal);
        // Every namespace the runtime carries is under eQuantic, so the platform's thousands of types are
        // never walked.
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
            foreach (var root in assembly.GlobalNamespace.GetNamespaceMembers().Where(space => space.Name == "eQuantic"))
                Collect(root, runtime, source: false);
        if (runtime.Count == 0) return false;

        var declared = new HashSet<string>(StringComparer.Ordinal);
        Collect(compilation.Assembly.GlobalNamespace, declared, source: true);
        foreach (var referenced in compilation.ReferencedCompilations())
            Collect(referenced.Assembly.GlobalNamespace, declared, source: true);
        return declared.Overlaps(runtime);
    }

    private static readonly ConditionalWeakTable<Compilation, StrongBox<bool>> Unwarned = new();

    /// <summary>
    /// Whether code of this compilation, or of a project it references, may hand on a null C# warned nobody of: a project whose
    /// <c>Nullable</c> is not <c>enable</c>, or a file that turns annotations off itself (<c>#nullable disable</c>). Such a null
    /// reads as a text that is there wherever it arrives, in a project that has annotations on too (#3321). A file that turns
    /// the warnings alone off keeps its annotations, as .NET's own generators write theirs, and is none of these.
    /// <para>
    /// Two files that turn them off are none either, so that one of them does not have every text of the app asked: one a tool
    /// generated, as Razor writes a view's, whose members are each asked by themselves (<see cref="Strategies.TextNullness"/>), and a
    /// migration of Entity Framework's, which hands nothing on.
    /// </para>
    /// </summary>
    internal static bool LeavesNullsUnwarned(this Compilation compilation) =>
        Unwarned.GetValue(compilation, static whole => new StrongBox<bool>(
            whole.ReferencedCompilations().Prepend(whole).Any(LeavesThemUnwarned))).Value;

    private static bool LeavesThemUnwarned(Compilation one) =>
        one.Options.NullableContextOptions != NullableContextOptions.Enable
        || one.SyntaxTrees.Any(tree => TurnsThemOff(tree) && one.GetSemanticModel(tree) is var model
            // Where a file starts C# has annotations as the project sets them, and off in one a tool generated.
            && model.GetNullableContext(0).AnnotationsEnabled() && !HoldsOnlyMigrations(tree, model));

    private static bool TurnsThemOff(SyntaxTree tree) =>
        tree.GetRoot() is { ContainsDirectives: true } root
        && root.GetFirstDirective(line => line is NullableDirectiveTriviaSyntax
        {
            SettingToken.RawKind: (int)SyntaxKind.DisableKeyword, TargetToken.RawKind: not (int)SyntaxKind.WarningsKeyword,
        }) is not null;

    private static bool HoldsOnlyMigrations(SyntaxTree tree, SemanticModel model) =>
        tree.GetRoot().DescendantNodes(node => node is not TypeDeclarationSyntax).OfType<TypeDeclarationSyntax>().ToList() is { Count: > 0 } types
        && types.All(type => model.GetDeclaredSymbol(type)?.BaseType.IsNamed("Microsoft.EntityFrameworkCore.Migrations.Migration") == true);

    /// <summary>The twin names of the classes and structs under <paramref name="space"/>: those of the
    /// runtime's namespaces, or with <paramref name="source"/> those of every other namespace.</summary>
    private static void Collect(INamespaceSymbol space, HashSet<string> names, bool source)
    {
        foreach (var member in space.GetMembers())
        {
            if (member is INamespaceSymbol nested)
            {
                Collect(nested, names, source);
                continue;
            }

            if (member is not INamedTypeSymbol type) continue;
            var ofTheRuntime = type.IsRuntimeProvided();
            if (ofTheRuntime == source) continue;
            Types(type, names, source);
        }
    }

    private static void Types(INamedTypeSymbol type, HashSet<string> names, bool source)
    {
        if (type.TypeKind is TypeKind.Class or TypeKind.Struct)
        {
            names.Add(type.TwinReference());
            // A type of the runtime's is imported under every name it is exported by (`BuildContext`).
            if (!source) names.Add(Services.RuntimeProvidedTypeScanner.ExportedName(type, asValue: false));
        }
        foreach (var nested in type.GetTypeMembers()) Types(nested, names, source);
    }

    /// <summary>Every compilation this one references as a compilation, directly or through another,
    /// each once.</summary>
    public static IEnumerable<Compilation> ReferencedCompilations(this Compilation compilation)
    {
        var seen = new HashSet<Compilation>(ReferenceEqualityComparer.Instance) { compilation };
        var pending = new Queue<Compilation>();
        pending.Enqueue(compilation);
        while (pending.Count > 0)
        {
            foreach (var reference in pending.Dequeue().References)
            {
                if (reference is not CompilationReference { Compilation: { } referenced } || !seen.Add(referenced))
                    continue;
                pending.Enqueue(referenced);
                yield return referenced;
            }
        }
    }
}
