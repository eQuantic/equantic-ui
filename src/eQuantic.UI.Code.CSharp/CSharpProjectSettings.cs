using eQuantic.UI.Primitives;

namespace eQuantic.UI.Code.CSharp;

/// <summary>
/// What a C# project is, in the words a csproj says it with. Every one has the value a new project has, so an editor over a
/// snippet needs none of them.
/// </summary>
[ServerOnly]
public sealed record CSharpProjectSettings
{
    /// <summary>The assembly the project builds, whose internals its own files see and an <c>InternalsVisibleTo</c> names.</summary>
    public string AssemblyName { get; init; } = "App";

    /// <summary>
    /// The paths of the assemblies the project references. An XML file beside one, of its name, is its documentation. Null is
    /// <see cref="FrameworkReferences"/>, and a project that references more says both:
    /// <c>[.. CSharpProjectSettings.FrameworkReferences, typeof(Shape).Assembly.Location]</c>.
    /// </summary>
    public IReadOnlyList<string>? References { get; init; }

    /// <summary>Whether every file sees the namespaces a new project imports: <c>System</c>, <c>System.Linq</c> and the
    /// others of <c>ImplicitUsings</c>.</summary>
    public bool ImplicitUsings { get; init; } = true;

    /// <summary>The namespaces every file sees besides, as a csproj's <c>Using</c> items.</summary>
    public IReadOnlyList<string> Usings { get; init; } = [];

    /// <summary>The version of the language, as a csproj writes it: <c>latest</c>, <c>preview</c>, <c>13</c>.</summary>
    public string LangVersion { get; init; } = "latest";

    /// <summary>Whether a reference says it can be null.</summary>
    public bool Nullable { get; init; } = true;

    /// <summary>Whether <c>unsafe</c> code compiles.</summary>
    public bool AllowUnsafeBlocks { get; init; }

    /// <summary>The symbols an <c>#if</c> finds defined, besides those of the .NET the project references: <c>NET</c>,
    /// <c>NET10_0</c>, <c>NET8_0_OR_GREATER</c> and the others a build defines.</summary>
    public IReadOnlyList<string> DefineConstants { get; init; } = ["TRACE", "DEBUG"];

    /// <summary>
    /// The assemblies of the .NET this app is written for: its reference pack, whose types carry their documentation. A published
    /// app has the pack in a folder of its own, <c>csharp-references</c>, as one that carries its .NET has from its build, and any
    /// other that runs from its build finds the .NET SDK's. Where neither is, they are the runtime's own, and none in a single
    /// file moved away from that folder.
    /// </summary>
    public static IReadOnlyList<string> FrameworkReferences => FrameworkAssemblies.Paths;
}
