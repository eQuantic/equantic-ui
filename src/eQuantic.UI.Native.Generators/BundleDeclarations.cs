using eQuantic.UI;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace eQuantic.UI.Native.Generators;

/// <summary>
/// Reads <c>builder.Bundle.…</c> out of <c>Program.cs</c>, so the app states what the system reads
/// about it in C# and the generator writes the assembly declaration the build turns into an
/// Info.plist.
/// <para>
/// The same shape as <see cref="CapabilityDeclarations"/> and <see cref="EntitlementDeclarations"/>
/// — one idiom for platform facts, whether what is being asked is a person, the operating system,
/// or the Finder.
/// </para>
/// </summary>
internal static class BundleDeclarations
{
    private const string BuilderType = "eQuantic.UI.Native.Hosting.PhotonBundleBuilder";

    internal static readonly DiagnosticDescriptor ValueMustBeConstant = new(
        "EQ3005", "A bundle key's value must be a constant",
        // "An argument", not "the value": Key and Flag take a key as well, and it is just as
        // likely to be the non-constant one — a message that names the wrong argument sends
        // someone to the wrong half of their own call. Nor "a const STRING": these methods take a
        // bool and an enum too.
        "An argument passed to builder.Bundle.{0}() is built at run time, and the Info.plist is "
        + "written at BUILD time — so it would never reach the app's manifest. Pass something the "
        + "compiler can evaluate: a literal, a const, or an AppCategory member.",
        "eQuantic.UI", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <summary>
    /// A fact stated by NAME that an iPhone's manifest leaves out (<see cref="PhoneFactRule"/>). The methods that
    /// write one carry .NET's own mark for it, and <c>CA1416</c> names their line: a key has no method to mark, and
    /// a line of the build's log is not shown by the terminal a developer builds in.
    /// </summary>
    internal static readonly DiagnosticDescriptor NotInAPhonesManifest = new(
        "EQ3009", "An iPhone's manifest leaves this fact out",
        "{0} is left out of an iPhone's manifest: {1}. A line meant for a Mac alone goes under "
        + "if (OperatingSystem.IsMacOS()).",
        "eQuantic.UI", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    /// <summary>
    /// One declared fact: Apple's key, the value as text, and how to write it. A null
    /// <paramref name="key"/> means the call was ours but its value could not be read at build
    /// time — reported at <paramref name="location"/> rather than silently dropped.
    /// </summary>
    internal readonly struct Declaration(
        string? key, string value, string kind, string method, Location location)
    {
        /// <summary>Apple's key, or null when the value could not be read at build time.</summary>
        internal string? Key { get; } = key;

        /// <summary>The value, as text — <see cref="Kind"/> decides how it is written.</summary>
        internal string Value { get; } = value;

        /// <summary>Text, Flag or UrlScheme — the name of a PhotonBundleValueKind member.</summary>
        internal string Kind { get; } = kind;

        /// <summary>The builder method that stated it, so a diagnostic can name it.</summary>
        internal string Method { get; } = method;

        /// <summary>Where it was written.</summary>
        internal Location Location { get; } = location;

        /// <summary>
        /// Why an iPhone's manifest leaves this fact out, when the line stating it by name has to be told so: null for
        /// a fact it takes, and for one a method states.
        /// </summary>
        internal string? LeftOutBecause { get; } =
            key is null || method is not ("Key" or "Flag") ? null
            : PhoneFactRule.OnlyAMacReads(key) ? "only a Mac reads it"
            : PhoneFactRule.SettledByTheProject(key) is { } property ? $"it comes from the project's {property} there"
            : null;
    }

    private static readonly string[] Methods =
    [
        "Copyright", "Category", "MinimumSystemVersion", "Agent", "UrlScheme", "Key", "Flag",
    ];

    internal static bool MightDeclare(SyntaxNode node) =>
        BuilderCall.MethodName(node) is { } name && System.Array.IndexOf(Methods, name) >= 0;

    /// <summary>The fact, or null when this call is not one of ours, or is for another system than the one being built.</summary>
    internal static Declaration? Read(GeneratorSyntaxContext context)
    {
        if (context.SemanticModel.GetOperation(context.Node) is not IInvocationOperation invocation)
            return null;
        if (invocation.TargetMethod.ContainingType?.ToDisplayString() != BuilderType) return null;

        var method = invocation.TargetMethod.Name;
        // A line under .NET's guard for another system never runs where this build's facts are read, so it states
        // nothing here: not its value, which would win over the one this system's own line states, and not a
        // mistake in it.
        if (PlatformGuard.KeepsOff(Readers(context.SemanticModel.Compilation, method), context.Node, context.SemanticModel))
            return null;

        var location = context.Node.GetLocation();
        var arguments = invocation.Arguments;

        Declaration Unreadable(string kind) => new(null, "", kind, method, location);
        Declaration Fact(string key, string value, string kind) => new(key, value, kind, method, location);

        switch (method)
        {
            // No argument at all: the method IS the fact.
            case "Agent":
                return Fact("LSUIElement", "true", "Flag");

            case "Copyright":
                return Constant(arguments, 0) is { } notice
                    ? Fact("NSHumanReadableCopyright", notice, "Text")
                    : Unreadable("Text");

            case "MinimumSystemVersion":
                return Constant(arguments, 0) is { } version
                    ? Fact("LSMinimumSystemVersion", version, "Text")
                    : Unreadable("Text");

            case "Category":
                return AppleCategory(EnumMemberName(arguments, 0)) is { } category
                    ? Fact("LSApplicationCategoryType", category, "Text")
                    : Unreadable("Text");

            case "UrlScheme":
                // Not written under a key of its own: the schemes are collected into the one
                // CFBundleURLTypes array the system reads.
                if (Constant(arguments, 0) is not { } declared) return Unreadable("UrlScheme");
                // An EMPTY constant is not an unreadable one: the shared rule drops it, and
                // reporting "this value is built at run time" over a literal "" would be a
                // diagnostic that describes the wrong problem.
                return BundleFactRule.Scheme(declared) is { } scheme ? Fact("", scheme, "UrlScheme") : null;

            // The KEY goes through the shared rule; the VALUE is left exactly as written, because a
            // copyright line's spacing is the app's business and an Apple key's never is.
            case "Key":
                if (Constant(arguments, 0) is not { } key || Constant(arguments, 1) is not { } value)
                    return Unreadable("Text");
                return BundleFactRule.Key(key) is { } named ? Fact(named, value, "Text") : null;

            case "Flag":
                if (Constant(arguments, 0) is not { } flagKey || Boolean(arguments, 1) is not { } flag)
                    return Unreadable("Flag");
                return BundleFactRule.Key(flagKey) is { } namedFlag
                    ? Fact(namedFlag, flag ? "true" : "false", "Flag")
                    : null;

            default:
                return null;
        }
    }

    /// <summary>
    /// The systems that read what <paramref name="method"/> states off the app being built. A desktop's build is one
    /// for every desktop: the Mac's Info.plist is written from it, and Windows registers the URL schemes it finds.
    /// </summary>
    private static string[] Readers(Compilation compilation, string method) =>
        PlatformGuard.IsAnIPhones(compilation) ? ["IOS"]
        : PlatformGuard.IsAnAndroids(compilation) ? ["Android"]
        : method == "UrlScheme" ? ["MacOS", "Windows"]
        : ["MacOS"];

    private static string? Constant(System.Collections.Immutable.ImmutableArray<IArgumentOperation> arguments, int index) =>
        arguments.Length > index && arguments[index].Value.ConstantValue is { HasValue: true, Value: string value }
            ? value
            : null;

    private static bool? Boolean(System.Collections.Immutable.ImmutableArray<IArgumentOperation> arguments, int index) =>
        arguments.Length > index && arguments[index].Value.ConstantValue is { HasValue: true, Value: bool value }
            ? value
            : null;

    /// <summary>
    /// The NAME of the enum member passed, found from the constant it reduces to.
    /// <para>
    /// By name and never by ordinal, which is a lesson this repository paid for once already: an
    /// enum member inserted in the middle shifted every value after it, and a manifest quietly
    /// declared Motion where the app had asked for Location. A name that stops matching is a
    /// compile error in the map below; an ordinal that shifts is a wrong app.
    /// </para>
    /// </summary>
    private static string? EnumMemberName(
        System.Collections.Immutable.ImmutableArray<IArgumentOperation> arguments, int index)
    {
        if (arguments.Length <= index) return null;
        var argument = arguments[index].Value;
        if (argument.ConstantValue is not { HasValue: true, Value: { } constant }) return null;
        if (argument.Type is not INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType) return null;

        return enumType.GetMembers()
            .OfType<IFieldSymbol>()
            .FirstOrDefault(field => field.HasConstantValue && Equals(field.ConstantValue, constant))
            ?.Name;
    }

    /// <summary>Apple's spelling, by the member's NAME. Spelled here because a source generator
    /// sees the CALL and never the method body that maps it — the same split the entitlements
    /// builder lives with, and a test walks the enum to prove neither side has drifted.</summary>
    internal static string? AppleCategory(string? member) => member switch
    {
        "Utilities" => "public.app-category.utilities",
        "DeveloperTools" => "public.app-category.developer-tools",
        "Productivity" => "public.app-category.productivity",
        "Business" => "public.app-category.business",
        "Finance" => "public.app-category.finance",
        "GraphicsDesign" => "public.app-category.graphics-design",
        "Photography" => "public.app-category.photography",
        "Music" => "public.app-category.music",
        "Video" => "public.app-category.video",
        "Education" => "public.app-category.education",
        "SocialNetworking" => "public.app-category.social-networking",
        "News" => "public.app-category.news",
        "Reference" => "public.app-category.reference",
        "HealthcareFitness" => "public.app-category.healthcare-fitness",
        "Games" => "public.app-category.games",
        _ => null,   // None, or a member added without its Apple spelling — the test catches that.
    };
}
