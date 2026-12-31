using System.Text;
using eQuantic.UI.Compiler.Services;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// <c>eQuantic.UI.Material</c> is held to what its marker promises (#2464, <c>design.md</c> decision 10): a package of
/// write-once C# answers in the browser what it answers on .NET. Its own files, read from <c>src/eQuantic.UI.Material</c>
/// and never copied, are compiled into one source with the cases and executed on both sides: the baseline's roles,
/// the roles of two seeds, a seeded theme's vocabulary colours, and its shape scale, its type scale and a slot. The
/// members read are the package's own, asked of the model, so a role or a colour #1045 adds is read with no new case.
/// </summary>
public class MaterialPackageConformanceTests
{
    private static readonly Lazy<string> Source = new(Compose);

    public static TheoryData<string, string> Cases() => new()
    {
        { "the baseline's roles", "return MaterialProbe.Roles(MaterialTheme.Instance);" },
        { "a blue seed's roles", "return MaterialProbe.Roles(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)));" },
        { "a red seed's roles", "return MaterialProbe.Roles(MaterialTheme.FromSeed(Color.FromRgb(0xB3, 0x26, 0x1E)));" },
        { "a seeded theme's vocabulary colours", "return MaterialProbe.Colours(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)));" },
        { "its shape, type and slot", "return MaterialProbe.Scales(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)));" },
        // Each level's list of shadows (#2482), two layers a level.
        { "its elevation, level by level", "return MaterialProbe.Elevations(MaterialTheme.Instance);" },
        // The buttons' recipes (#2568): every kind, at rest and disabled, resolved by the browser's twin of a part look from the
        // package's own transpiled recipes, against what .NET resolves.
        { "its buttons, kind by kind and state by state", "return MaterialProbe.Buttons(MaterialTheme.FromSeed(Color.FromRgb(0x00, 0x50, 0xA0)));" },
    };

    [SkippableTheory]
    [MemberData(nameof(Cases))]
    public void TheMaterialPackage_AnswersInTheBrowserAsOnDotNet(string name, string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ModuleGraph.AssertSameAsDotNet(Source.Value, typeAnnotations: true, (name, statements));
    }

    /// <summary>
    /// The package's files as one source, which is what the harness compiles on each side: their usings and the
    /// package's implicit ones first, then each file's namespace as a block, and the probe that reads the package.
    /// </summary>
    private static string Compose()
    {
        var project = Path.Combine(RepoRoot.Find() ?? throw new InvalidOperationException("No repository root."), "src", "eQuantic.UI.Material");
        var files = Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                           && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Order(StringComparer.Ordinal)
            .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), ParseDefaults.Options).GetCompilationUnitRoot())
            .ToList();
        // The usings the package's build generates (ImplicitUsings), read from where it wrote them.
        var implicitUsings = Directory.EnumerateFiles(Path.Combine(project, "obj"), "*.GlobalUsings.g.cs", SearchOption.AllDirectories)
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(1)
            .SelectMany(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), ParseDefaults.Options).GetCompilationUnitRoot().Usings)
            .Select(directive => directive.WithGlobalKeyword(default).WithoutTrivia().NormalizeWhitespace().ToFullString());
        var usings = implicitUsings
            .Concat(files.SelectMany(file => file.Usings).Select(directive => directive.WithoutTrivia().NormalizeWhitespace().ToFullString()))
            .Append("using eQuantic.UI.Material;")
            .Distinct(StringComparer.Ordinal);
        var body = new StringBuilder();
        foreach (var file in files)
        {
            foreach (var member in file.Members)
            {
                body.AppendLine(member is FileScopedNamespaceDeclarationSyntax scoped
                    ? SyntaxFactory.NamespaceDeclaration(scoped.Name, scoped.Externs, scoped.Usings, scoped.Members).NormalizeWhitespace().ToFullString()
                    : member.ToFullString());
            }
        }
        var composed = string.Join("\n", usings) + "\n\n" + body;
        return composed + "\n" + Probe(composed);
    }

    /// <summary>
    /// The class that reads the package, written from what the package declares: every colour role of
    /// <c>MaterialColorRoles</c>, every colour a <c>MaterialTheme</c> answers and every variant's five, and its shape
    /// and type scales over every member of their enums.
    /// </summary>
    private static string Probe(string composed)
    {
        var compilation = CSharpCompilation.Create("MaterialProbe", [CSharpSyntaxTree.ParseText(composed, ParseDefaults.Options)],
            [TestReferences.Of(typeof(object).Assembly.Location), TestReferences.Of(typeof(VisualNode).Assembly.Location)]);
        var roles = compilation.GetTypeByMetadataName("eQuantic.UI.Material.MaterialColorRoles")
            ?? throw new InvalidOperationException("The package declares no MaterialColorRoles.");
        var theme = compilation.GetTypeByMetadataName("eQuantic.UI.Material.MaterialTheme")
            ?? throw new InvalidOperationException("The package declares no MaterialTheme.");
        static IEnumerable<string> Tokens(INamedTypeSymbol type) => type.GetMembers().OfType<IPropertySymbol>()
            .Where(property => property is { DeclaredAccessibility: Accessibility.Public, IsStatic: false }
                && property.Type.ToDisplayString() == typeof(ColorToken).FullName)
            .Select(property => property.Name);
        string Lines(IEnumerable<string> reads) => string.Concat(reads.Select(read => $"        lines.Add({read});\n"));

        var roleReads = Lines(Tokens(roles).Select(role => $"\"{role} \" + T(roles.{role})"));
        var colourReads = Lines(Tokens(theme).Select(colour => $"\"{colour} \" + T(theme.{colour})")
            .Concat(Enum.GetNames<Variant>().SelectMany(variant => new[] { "Base", "OnBase", "Pressed", "Subtle", "OnSubtle" }
                .Select(part => $"\"{variant}.{part} \" + T(theme.Colors(Variant.{variant}).{part})"))));
        var scaleReads = Lines(Enum.GetNames<ShapeScale>().Select(scale => $"\"Shape.{scale} \" + theme.Shape(ShapeScale.{scale})")
            .Concat(Enum.GetNames<TypeRole>().Select(role =>
                $"\"Type.{role} \" + theme.Type(TypeRole.{role}).Size + \" \" + theme.Type(TypeRole.{role}).LineHeight + \" \" + theme.Type(TypeRole.{role}).Weight"))
            .Append("\"DisabledOpacity \" + theme.DisabledOpacity")
            .Append("\"Button.MinWidth \" + theme.Button?.MinWidth")
            .Append("\"Button.Gap.Medium \" + theme.Button?.Controls?.Gap?.Medium?.Value"));
        // Each variant's look, laid over a box, at rest and disabled; and the elevated button handed to three of them.
        var buttonReads = Lines(Enum.GetNames<Variant>().SelectMany(variant => new[] { "false", "true" }.Select(disabled =>
                $"Look(\"{variant} {disabled}\", theme.Button!.Container!.Of(Variant.{variant}), theme, Variant.{variant}, {disabled})"))
            .Concat(new[] { "Primary", "Outline", "Link" }.SelectMany(variant => new[] { "false", "true" }.Select(disabled =>
                $"Look(\"Elevated {variant} {disabled}\", MaterialButtons.Elevated.Container!.Of(Variant.{variant}), theme, Variant.{variant}, {disabled})"))));
        return $$"""
            public static class MaterialProbe
            {
                private static string C(Color c) => c.R + "," + c.G + "," + c.B + "," + c.A;

                private static string T(ColorToken t) => C(t.Light) + " " + C(t.Dark) + " " + C(t.MoreLight) + " " + C(t.MoreDark);

                public static string Roles(IAppTheme theme)
                {
                    var roles = theme.Value<MaterialColorRoles>();
                    var lines = new List<string>();
            {{roleReads}}
                    return string.Join("\n", lines);
                }

                public static string Colours(MaterialTheme theme)
                {
                    var lines = new List<string>();
            {{colourReads}}
                    return string.Join("\n", lines);
                }

                private static string N(ColorToken? t) => t is { } x ? T(x) : "none";

                private static string Fill(Brush? fill) => fill is SolidBrush solid ? T(solid.Color) : "none";

                private static string Diff(StyleDiff? d) => d is null ? "-" : Fill(d.Background) + "/" + (d.Elevation is { } e ? e.ToString() : "-");

                private static string Look(string name, PartStyle look, IAppTheme theme, Variant variant, bool disabled)
                {
                    var box = look.ApplyTo(new BoxStyle(), theme, variant, disabled);
                    return name + " " + Fill(box.Background) + " | " + N(box.Foreground) + " | " + (!box.Border.IsNone ? T(box.Border.Start.Color) : "-")
                        + " | " + box.Border.Start.Width + " | " + box.Elevation + " | " + box.Padding.Start.Value + " | " + Diff(box.Hover) + " | " + Diff(box.Focus) + " | " + Diff(box.Pressed);
                }

                public static string Buttons(MaterialTheme theme)
                {
                    var lines = new List<string>();
            {{buttonReads}}
                    return string.Join("\n", lines);
                }

                public static string Elevations(MaterialTheme theme)
                {
                    var lines = new List<string>();
                    for (var level = 0; level <= 5; level++)
                        foreach (var shadow in theme.Elevation(level))
                            lines.Add(level + " " + shadow.OffsetX + " " + shadow.OffsetY + " " + shadow.Blur + " " + shadow.Spread
                                + " " + shadow.Inner + " " + T(shadow.Color));
                    return string.Join("\n", lines);
                }

                public static string Scales(MaterialTheme theme)
                {
                    var lines = new List<string>();
            {{scaleReads}}
                    return string.Join("\n", lines);
                }
            }
            """;
    }
}
