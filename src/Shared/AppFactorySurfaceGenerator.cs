using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace eQuantic.UI.Generators;

/// <summary>
/// Writes the app's own half of the declarative surface.
/// <para>
/// The SDK's components are reachable without <c>new</c> because a hand-written class gives each
/// one a factory named after it. An app's components had no such class, so a screen that composed
/// both read with a seam down the middle — <c>Text(…)</c> beside <c>new MyCard(…)</c> — and the
/// only fix was for every developer to hand-roll the same class and remember to keep it in step
/// with their components. That is a convention to learn; this is a build that already knows.
/// </para>
/// <para>
/// One factory per component, because the surface transpiles to a JavaScript twin and JS methods do
/// not overload. The constructor is the WIDEST — the same rule the emitter applies when it collapses
/// overloads, so the generated factory and the transpiled constructor never disagree — unless one is
/// elected with <c>[UiFactory]</c>.
/// </para>
/// </summary>
[Generator]
public sealed class AppFactorySurfaceGenerator : IIncrementalGenerator
{
    /// <summary>
    /// FullyQualifiedFormat drops the <c>?</c> on a nullable reference type, so a component
    /// declaring <c>string? eyebrow = null</c> came out of here as <c>string eyebrow = null</c> —
    /// CS8625 in every consumer with nullable enabled, in generated code they cannot edit, and a
    /// hard build failure for anyone who treats warnings as errors. The signature also lied about
    /// what the factory accepts.
    /// </summary>
    /// <summary>The type without its nullable annotation. A capability is resolved by its
    /// interface — <c>Resolve&lt;IClock&gt;()</c>, never <c>Resolve&lt;IClock?&gt;()</c>, which is a
    /// different call and says nothing the method's own return type does not already say.</summary>
    private static string Unannotated(string type) =>
        type.EndsWith("?", StringComparison.Ordinal) ? type.Substring(0, type.Length - 1) : type;

    private static readonly SymbolDisplayFormat FullyQualifiedWithNullability =
        SymbolDisplayFormat.FullyQualifiedFormat.WithMiscellaneousOptions(
            SymbolDisplayFormat.FullyQualifiedFormat.MiscellaneousOptions
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    internal static readonly DiagnosticDescriptor AmbiguousElection = new(
        "EQ3101", "A component elects more than one factory constructor",
        "'{0}' marks {1} constructors with [UiFactory]. A component gets ONE factory — the twin is "
        + "JavaScript, which has no overloads — so the election needs a single winner.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    internal static readonly DiagnosticDescriptor NameCollision = new(
        "EQ3102", "Two components share a name",
        "'{0}' and '{1}' have the same name, so only one can own the factory called '{2}'. Rename "
        + "one, or keep them apart and build the other with `new`.",
        "eQuantic.UI", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var components = context.SyntaxProvider.CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax { BaseList: not null },
                transform: static (ctx, token) => Describe(ctx, token))
            .Where(static component => component is not null)
            .Collect();

        // A referenced PROJECT's components get factories too (#818). The SDK names the assemblies that came
        // from projects, one a line, in a file it hands the compiler (ReferencedProjectsFile): a package's
        // components have no source eqc compiles, so no module a factory could import. A file and not a
        // compiler-visible property, because an analyzer config ends a value at ';' or '#' and reads the rest
        // of the line as a comment, so only the first project got its factories (#1803).
        var projects = context.AdditionalTextsProvider
            .Where(static file => string.Equals(System.IO.Path.GetFileName(file.Path), ReferencedProjectsFile,
                System.StringComparison.Ordinal))
            .Select(static (file, token) => ProjectNames(file, token))
            .Collect();
        var referenced = context.CompilationProvider.Combine(projects)
            .Select(static (pair, token) => ReferencedComponents(pair.Left, pair.Right, token));

        // An app that composes its own components with `new` says so in its project, and the SDK makes the property
        // visible here: the assembly this generator is in writes more than the surface, so leaving it out is no switch.
        var wanted = context.AnalyzerConfigOptionsProvider.Select(static (options, _) =>
            !(options.GlobalOptions.TryGetValue("build_property.EqGenerateFactorySurface", out var written)
              && string.Equals(written, "false", System.StringComparison.OrdinalIgnoreCase)));

        context.RegisterSourceOutput(components.Combine(referenced).Combine(context.CompilationProvider).Combine(wanted),
            static (spc, pair) =>
            {
                if (pair.Right) Emit(spc, pair.Left.Left.Left, pair.Left.Left.Right, pair.Left.Right);
            });
    }

    /// <summary>The file the SDK writes and hands the compiler: the referenced projects' assembly names, one a line.</summary>
    internal const string ReferencedProjectsFile = "equantic.factory-projects.txt";

    /// <summary>The names a list holds: every line that is not blank, as it is written.</summary>
    private static ImmutableArray<string> ProjectNames(AdditionalText file, System.Threading.CancellationToken token)
    {
        if (file.GetText(token) is not { } text) return ImmutableArray<string>.Empty;
        return text.Lines.Select(line => line.ToString().Trim()).Where(name => name.Length > 0).ToImmutableArray();
    }

    /// <summary>Every component with a factory in the assemblies of the projects the app references.</summary>
    private static ImmutableArray<Component> ReferencedComponents(
        Compilation compilation, ImmutableArray<ImmutableArray<string>> lists, System.Threading.CancellationToken token)
    {
        var projects = new HashSet<string>(lists.SelectMany(names => names), System.StringComparer.Ordinal);
        if (projects.Count == 0) return ImmutableArray<Component>.Empty;
        var found = ImmutableArray.CreateBuilder<Component>();
        foreach (var assembly in compilation.SourceModule.ReferencedAssemblySymbols)
        {
            if (!projects.Contains(assembly.Name)) continue;
            Collect(assembly.GlobalNamespace, found, token);
        }
        return found.ToImmutable();
    }

    private static void Collect(INamespaceOrTypeSymbol container, ImmutableArray<Component>.Builder found,
        System.Threading.CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (container is INamespaceSymbol ns)
            foreach (var inner in ns.GetNamespaceMembers()) Collect(inner, found, token);
        foreach (var type in container.GetTypeMembers())
        {
            if (Describe(type) is { } component) found.Add(component);
            Collect(type, found, token);
        }
    }

    private static void Emit(SourceProductionContext spc, ImmutableArray<Component?> all,
        ImmutableArray<Component> referenced, Compilation compilation)
    {
        var own = all.Where(c => c is not null).Select(c => c!).ToList();
        // The app's own first: a referenced component named like one of the app's loses the factory to it,
        // with the same warning two of the app's own get (EQ3102).
        var found = own.Concat(referenced).ToList();
        foreach (var component in found.Where(c => c.ElectedCount > 1))
            spc.ReportDiagnostic(Diagnostic.Create(AmbiguousElection, component.Location,
                component.Name, component.ElectedCount));

        var usable = found.Where(c => c.ElectedCount <= 1).ToList();
        if (usable.Count == 0) return;

        // Two components with the same name would emit the same factory twice — which does not
        // compile, and which the developer would read as the generator being broken rather than as
        // a name they own. Report it and keep the first, so the rest of the surface still exists.
        var byName = new Dictionary<string, Component>();
        foreach (var component in usable.OrderBy(c => c.IsReferenced).ThenBy(c => c.FullName, System.StringComparer.Ordinal))
        {
            if (byName.TryGetValue(component.Name, out var winner))
            {
                spc.ReportDiagnostic(Diagnostic.Create(NameCollision, component.Location,
                    winner.FullName, component.FullName, component.Name));
                continue;
            }
            byName[component.Name] = component;
        }

        // The surface lives in the namespace the app's components share — the shortest common one,
        // so a project that grew subfolders still gets ONE surface rather than several. A referenced
        // project's namespace is its own and does not narrow it; an app whose only components are a
        // library's has its surface in the namespace its assembly is named by, and so has one whose own
        // share no namespace: a file it links from another app's folder keeps that app's, and one linked
        // file took every factory from the app without a word (#2744).
        var surfaceNamespace = CommonNamespace(byName.Values.Where(c => !c.IsReferenced).Select(c => c.Namespace));
        if (surfaceNamespace.Length == 0) surfaceNamespace = NamespaceOf(compilation.AssemblyName);
        if (surfaceNamespace.Length == 0) return;

        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        // Nobody can act on a warning in this file, and one stops the build of an app that treats warnings as errors: a
        // default of null the constructor's own file is not checked for, or a parameter's type marked [Obsolete] or
        // [Experimental], which is the constructor's to answer for. What a call has to be told is on the factory.
        source.AppendLine("#pragma warning disable");
        // The global using is what makes the factories reachable with no import in any file — the
        // same way the SDK puts its own surface in scope.
        source.AppendLine($"global using static {surfaceNamespace}.AppUI;");
        // A component's statics stay reachable as `ProductEditor.Toggled(…)` (#1781). The factory brought in
        // by the line above and the type a file brings in with `using` stand at one level, and C# took the
        // method, so the call did not compile where the component's namespace is not the caller's. An
        // alias outranks both there, and a call of the name still finds the factory.
        foreach (var name in ComponentAliases.Of(byName.Values.Where(c => c.HasStatics).Select(c => (c.Name, c.Namespace)), compilation))
            source.AppendLine($"global using {name} = {byName[name].FullName};");
        source.AppendLine();
        source.AppendLine($"namespace {surfaceNamespace};");
        source.AppendLine();
        source.AppendLine("/// <summary>The app's components, reachable without `new`. Generated.</summary>");
        source.AppendLine("public static class AppUI");
        source.AppendLine("{");
        foreach (var component in byName.Values.OrderBy(c => c.Name, System.StringComparer.Ordinal))
        {
            // A CAPABILITY never reaches the signature: a caller composing a component has no
            // container to reach into, and eqc already resolves it on the other side. The factory
            // asks the same scope the SSR pipeline arms, so both targets construct alike.
            // The values a parameter allows travel with it (EQ3106): a screen calls the factory, and the
            // analyzer reads the parameter the CALL binds.
            var declared = component.Parameters
                .Where(p => !p.IsDependency)
                .Select(p => p.Allowed + (p.Default is null ? $"{p.Type} {p.Name}" : $"{p.Type} {p.Name} = {p.Default}"))
                .ToList();
            // The node's key, every factory's last tail (#2500), as the SDK's own factories take it: the identity a
            // list's children are matched by on both targets, which a tree could set only with `new` before.
            if (component.KeyAt >= 0) declared.Insert(component.KeyAt, "string? key = null");
            var parameters = string.Join(", ", declared);
            // A capability the component declared it CANNOT work without is required by name: a
            // target that does not have it gets a sentence saying which one and where, instead of a
            // null that travels into the component and fails somewhere inside it. One the component
            // declared nullable is handed over as it comes — that is the author saying they cope.
            var arguments = string.Join(", ", component.Parameters.Select(p => p.IsDependency
                ? (p.IsRequired
                    ? $"global::eQuantic.UI.Primitives.CapabilityScope.Require<{Unannotated(p.Type)}>(\"{component.Name}\")"
                    : $"global::eQuantic.UI.Primitives.CapabilityScope.Resolve<{Unannotated(p.Type)}>()")
                : p.Argument));
            source.AppendLine($"    /// <summary>Builds a <see cref=\"{component.Name}\"/>.</summary>");
            // Qualified on the RIGHT of `new` only: the factory's own name shadows the type inside
            // this class, so `new Panel(…)` here would bind to the method and not compile.
            source.AppendLine(
                $"    {component.Marks}public static {component.FullName} {component.Name}({parameters}) => "
                + $"new {component.FullName}({arguments})" + (component.KeyAt >= 0 ? " { Key = key };" : ";"));
        }
        source.AppendLine("}");

        spc.AddSource("AppUI.g.cs", source.ToString());
    }

    /// <summary>
    /// The namespace an assembly's name says. A name may hold what a namespace does not, <c>my-shop</c> or
    /// <c>3d-viewer</c>, and the surface of such an app is written under <c>my_shop</c> and <c>_3d_viewer</c>, the
    /// way .NET names the root namespace of one: nobody types it, since the surface is in every file's scope.
    /// </summary>
    private static string NamespaceOf(string? assemblyName) =>
        string.Join(".", (assemblyName ?? "").Split(['.'], System.StringSplitOptions.RemoveEmptyEntries).Select(part =>
        {
            var name = new string(part.Select(c => SyntaxFacts.IsIdentifierPartCharacter(c) ? c : '_').ToArray());
            return SyntaxFacts.IsIdentifierStartCharacter(name[0]) && SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "_" + name;
        }));

    /// <summary>The longest namespace prefix every component shares, on dot boundaries.</summary>
    private static string CommonNamespace(IEnumerable<string> namespaces)
    {
        string? common = null;
        foreach (var ns in namespaces)
        {
            if (common is null) { common = ns; continue; }
            var a = common.Split('.');
            var b = ns.Split('.');
            var shared = 0;
            while (shared < a.Length && shared < b.Length && a[shared] == b[shared]) shared++;
            common = string.Join(".", a.Take(shared));
        }
        return common ?? "";
    }

    private sealed class Component
    {
        public Component(string ns, string name, string fullName, int electedCount,
            List<(string Type, string Name, string? Default, string Argument, bool IsDependency, bool IsRequired, string Allowed)> parameters, Location location,
            bool hasStatics, bool isReferenced, int keyAt, string marks)
        {
            Namespace = ns; Name = name; FullName = fullName;
            ElectedCount = electedCount; Parameters = parameters; Location = location; HasStatics = hasStatics;
            IsReferenced = isReferenced; KeyAt = keyAt; Marks = marks;
        }

        /// <summary>Where the factory's <c>key</c> tail sits among its own parameters, or -1 where the constructor
        /// takes a <c>key</c> of its own (<see cref="FactorySurface.KeyAt"/>).</summary>
        public int KeyAt { get; }

        /// <summary>What its author tells whoever builds it, written on the factory (<see cref="MarksOf"/>).</summary>
        public string Marks { get; }

        /// <summary>Whether it is declared in a referenced project rather than in the app (#818).</summary>
        public bool IsReferenced { get; }

        /// <summary>Whether it declares a static member the rest of the app may read: a helper, a constant.</summary>
        public bool HasStatics { get; }

        public string Namespace { get; }
        public string Name { get; }
        /// <summary>Globally qualified, so the factory body is never ambiguous.</summary>
        public string FullName { get; }
        public int ElectedCount { get; }
        public List<(string Type, string Name, string? Default, string Argument, bool IsDependency, bool IsRequired, string Allowed)> Parameters { get; }
        public Location Location { get; }
    }

    private static Component? Describe(GeneratorSyntaxContext ctx, System.Threading.CancellationToken token) =>
        ctx.SemanticModel.GetDeclaredSymbol(ctx.Node, token) is INamedTypeSymbol symbol ? Describe(symbol) : null;

    /// <summary>A component with a factory, from its symbol: the app's own, or one a referenced project
    /// declares, read as metadata.</summary>
    private static Component? Describe(INamedTypeSymbol symbol)
    {
        if (!FactorySurface.HasFactory(symbol)) return null;

        // WIDEST by default — the rule the emitter already applies to overloads — or the elected one.
        if (FactorySurface.Elect(symbol, out var elected) is not { } chosen) return null;

        var parameters = chosen.Parameters
            .Select(p => (
                Type: TypeOf(p),
                Name: Written(p.Name),
                Default: p.IsParams ? (p.Type.IsRefLikeType ? "default" : "null") : DefaultLiteral(p),
                Argument: p.IsParams && !p.Type.IsRefLikeType ? Written(p.Name) + " ?? []" : Written(p.Name),
                IsDependency: CapabilityRule.IsDependency(p.Type),
                IsRequired: CapabilityRule.IsRequired(p),
                Allowed: AllowedValues(p)))
            .ToList();

        return new Component(
            symbol.ContainingNamespace.ToDisplayString(),
            symbol.Name,
            symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
            elected,
            parameters,
            symbol.Locations.FirstOrDefault() ?? Location.None,
            symbol.TypeParameters.Length == 0 && symbol.GetMembers().Any(member =>
                (member.IsStatic || member is INamedTypeSymbol) && !member.IsImplicitlyDeclared
                && member is not IMethodSymbol { MethodKind: not MethodKind.Ordinary }
                && member.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal),
            symbol.Locations.All(location => !location.IsInSource),
            FactorySurface.KeyAt(chosen),
            MarksOf(symbol, chosen));
    }

    /// <summary>
    /// The <c>[Obsolete]</c> and the <c>[Experimental]</c> of a component or of the constructor mirrored, written again on
    /// its factory: a call of the factory is told what <c>new</c> would tell it, and the factory itself, which names the
    /// component whether the app uses it or not, is not refused for it. The constructor's own first, then the component's
    /// and those of the types it is declared in.
    /// </summary>
    private static string MarksOf(INamedTypeSymbol symbol, IMethodSymbol constructor)
    {
        var told = new List<ISymbol> { constructor };
        for (var at = symbol; at is not null; at = at.ContainingType) told.Add(at);
        var marks = new StringBuilder();
        foreach (var name in new[] { "System.ObsoleteAttribute", "System.Diagnostics.CodeAnalysis.ExperimentalAttribute" })
        {
            var mark = told.SelectMany(at => at.GetAttributes()).FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == name);
            if (mark is null) continue;
            var arguments = mark.ConstructorArguments.Select(value => value.ToCSharpString())
                .Concat(mark.NamedArguments.Select(named => named.Key + " = " + named.Value.ToCSharpString()));
            marks.Append($"[global::{name}({string.Join(", ", arguments)})] ");
        }

        return marks.ToString();
    }

    /// <summary>
    /// A parameter's type in the factory. A <c>params</c> collection is written as one the caller may leave out, null
    /// for none, since leaving it out of the constructor is what an empty one means: a plain array had to be passed,
    /// and after a parameter with a default it was CS1737 in a file the developer never wrote (#2744).
    /// </summary>
    private static string TypeOf(IParameterSymbol parameter)
    {
        var type = parameter.Type.ToDisplayString(FullyQualifiedWithNullability);
        return !parameter.IsParams || parameter.Type.IsRefLikeType || type.EndsWith("?") ? type : type + "?";
    }

    /// <summary>A parameter's name as code writes it: one that is a word of C#'s, <c>@event</c>, keeps its sign.</summary>
    private static string Written(string name) =>
        SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

    /// <summary>
    /// The parameter's <c>[AllowedValues]</c>, written again for the factory's parameter with its values
    /// and its words, each a literal: the mark's own spelling may name a constant the generated file
    /// cannot see. Empty for a parameter with no mark.
    /// </summary>
    private static string AllowedValues(IParameterSymbol parameter)
    {
        foreach (var attribute in parameter.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != "System.ComponentModel.DataAnnotations.AllowedValuesAttribute"
                || attribute.ConstructorArguments.Length != 1
                || attribute.ConstructorArguments[0].Kind != TypedConstantKind.Array)
                continue;
            var values = attribute.ConstructorArguments[0].Values.Select(Literal).ToList();
            // A value with no literal this file can write (an array, a type) leaves the mark off: the
            // factory then builds as it always did, and the constructor's own check still runs.
            if (values.Any(value => value is null)) return "";
            var arguments = values
                .Concat(attribute.NamedArguments
                    .Where(named => named.Key == "ErrorMessage" && named.Value.Value is string)
                    .Select(named => "ErrorMessage = " + named.Value.ToCSharpString()));
            return $"[global::System.ComponentModel.DataAnnotations.AllowedValues({string.Join(", ", arguments)})] ";
        }

        return "";
    }

    /// <summary>One value of the mark as a literal the generated file can write wherever it stands: a
    /// constant as C# spells it, an enum's value cast to its globally qualified type. Null otherwise.</summary>
    private static string? Literal(TypedConstant value) => value.Kind switch
    {
        TypedConstantKind.Primitive => value.ToCSharpString(),
        TypedConstantKind.Enum when value.Type is { } type =>
            $"({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})({value.Value})",
        _ => null,
    };

    /// <summary>
    /// A parameter's default, spelled so the factory MIRRORS the constructor — an omitted argument
    /// has to mean the same on both. Anything that cannot be written as a literal (a struct default
    /// such as <c>BoxStyle</c>) becomes <c>default</c>, which is exactly what it meant.
    /// </summary>
    private static string? DefaultLiteral(IParameterSymbol parameter)
    {
        if (!parameter.HasExplicitDefaultValue) return null;
        var value = parameter.ExplicitDefaultValue;
        if (value is null) return parameter.Type.IsValueType ? "default" : "null";

        // A nullable parameter's default is a value of the type under it, SizeVariant? size = SizeVariant.Large.
        var type = parameter.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable
            ? nullable.TypeArguments[0]
            : parameter.Type;
        if (type.TypeKind == TypeKind.Enum)
        {
            var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            var member = type.GetMembers().OfType<IFieldSymbol>()
                .FirstOrDefault(f => f.HasConstantValue && Equals(f.ConstantValue, value));
            // Flags put together have no member of their own, and what they mean is their value.
            return member is not null ? $"{name}.{Written(member.Name)}" : $"({name})({value})";
        }

        return value switch
        {
            bool flag => flag ? "true" : "false",
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char c => SymbolDisplay.FormatLiteral(c, quote: true),
            float f => Special(f, "float") ?? f.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "f",
            double d => Special(d, "double") ?? d.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "d",
            decimal m => m.ToString(System.Globalization.CultureInfo.InvariantCulture) + "m",
            _ => System.Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "default",
        };
    }

    /// <summary>A number no literal writes, by the name its type gives it. Null for every other.</summary>
    private static string? Special(double value, string type) =>
        double.IsNaN(value) ? type + ".NaN"
        : double.IsPositiveInfinity(value) ? type + ".PositiveInfinity"
        : double.IsNegativeInfinity(value) ? type + ".NegativeInfinity"
        : null;
}
