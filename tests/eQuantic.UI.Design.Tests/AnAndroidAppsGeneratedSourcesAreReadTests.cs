using FluentAssertions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A page of a Photon app built for Android draws with what its build generated (#2762). The editor names one folder, the
/// compiler's own, <c>obj/…/generated</c>, which on Android holds the app's Java bindings, and the SDK writes its catalogs
/// and the class of a .resx beside it, in <c>obj/…/equantic/generated</c>. A page that names <c>Vectors.BrandMark</c> did
/// not compile in the preview of an app whose build had passed.
/// </summary>
public sealed class AnAndroidAppsGeneratedSourcesAreReadTests : IDisposable
{
    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    private const string Page = """
        using eQuantic.UI.Primitives;

        [Page("/probe")]
        public sealed class Probe : eQuantic.UI.Primitives.StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(Strings.Hello + Greeter.Name, TypeRole.Heading, context.Theme.TextPrimary);
        }
        """;

    /// <summary>The project as an Android build leaves it: a binding where .NET for Android writes it, and the class of a
    /// .resx where the SDK does. Answers the folder the extension names (<c>resolveLayout</c>, extensions/vscode).</summary>
    private string Built()
    {
        var intermediate = Path.Combine(_probe.Directory, "obj", "Debug", "net10.0-android");
        Write(Path.Combine(intermediate, "generated", "src", "Greeter.cs"), "public static class Greeter { public static string Name => \"bound\"; }");
        Write(Path.Combine(intermediate, "equantic", "generated", "eQuantic.UI.Resources", "Strings.Designer.cs"),
            "internal static class Strings { internal static string Hello => \"hello\"; }");
        File.WriteAllText(_probe.Page, Page);
        return Path.Combine(intermediate, "generated");
    }

    private static void Write(string file, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    [Fact]
    public void WhatTheSdkWroteBesideTheBindings_IsReadWithThem()
    {
        var generated = Built();
        var session = Sessions.AnyPath();
        session.Initialize(_probe.Directory, _probe.RefsFile, generated);

        var marks = session.Diagnose(_probe.Page, Page);

        marks.Where(mark => mark.IsError).Select(mark => $"{mark.Code} {mark.Message}").Should().BeEmpty(
            "the page names a binding and the class of a .resx, and the app's build compiled both");
    }

    /// <summary>The folder beside the one a request names is still the host's to allow: a request that names a root itself
    /// opens the project, and reads nothing next to the root.</summary>
    [Fact]
    public void AFolderBesideTheRoot_IsNotRead()
    {
        File.WriteAllText(_probe.Page, Page);
        var beside = Path.Combine(Path.GetDirectoryName(_probe.Directory)!, "equantic", "generated", "eq-" + Guid.NewGuid().ToString("N"));
        Write(Path.Combine(beside, "Strings.Designer.cs"), "internal static class Strings { internal static string Hello => \"outside\"; }");
        try
        {
            var session = new DesignSession(Options.Create(new DesignEngineOptions { Roots = { _probe.Directory } }));
            session.Initialize(_probe.Directory, _probe.RefsFile, generatedDir: _probe.Directory);

            session.Diagnose(_probe.Page, Page).Should().Contain(mark => mark.IsError && mark.Message.Contains("Strings"),
                "a class outside the root is not part of the project");
        }
        finally { Directory.Delete(beside, recursive: true); }
    }
}
