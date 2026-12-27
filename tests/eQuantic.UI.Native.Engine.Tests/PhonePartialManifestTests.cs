using eQuantic.UI.Build;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What an app declared in C#, as the partial Info.plist Apple's packaging merges into an iPhone
/// app. The URL schemes reached the Mac's bundle and stopped there (#777): a phone build read the
/// permission sentences off the assembly and never the schemes beside them, so a link opened
/// nothing.
/// <para>
/// This assembly declares two schemes and no capability (see <c>MacAppPackagingTests</c>), which is
/// the case that wrote no file at all.
/// </para>
/// </summary>
public class PhonePartialManifestTests
{
    private static readonly string Declaring = typeof(PhonePartialManifestTests).Assembly.Location;
    private static readonly string DeclaringNothing = typeof(DisplayList).Assembly.Location;

    private static string Scratch() =>
        Path.Combine(Path.GetTempPath(), "eq-partial-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void TheSchemesAnAppDeclares_ReachTheManifest_NamedByTheAppsIdentifier()
    {
        var directory = Scratch();
        try
        {
            var plist = Path.Combine(directory, "obj", "Capabilities.plist");

            CapabilityManifest.Write(Declaring, plist, "com.acme.app").Should().BeTrue(
                "an app that declares only a scheme still has something for the system to read");

            var written = File.ReadAllText(plist);
            written.Should().Contain("<key>CFBundleURLTypes</key>");
            written.Should().Contain("<key>CFBundleURLName</key>").And.Contain("<string>com.acme.app</string>");
            written.Should().Contain("<string>acme</string>").And.Contain("<string>acme-beta</string>");
            // One entry holding both schemes, as the Mac's bundle writes it: they are the same app.
            Occurrences(written, "<key>CFBundleURLSchemes</key>").Should().Be(1);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// A fact stated on <c>builder.Bundle</c> reached the Mac and stopped there (#878): an iPhone's
    /// manifest read the schemes and nothing else, so <c>builder.Bundle.Key(...)</c> built green and the
    /// key was not in the app. A fact only a Mac reads stays out. This assembly states a copyright, a
    /// display name and two of the Mac's facts (see <c>MacAppPackagingTests</c>).
    /// </summary>
    [Fact]
    public void AFactAnIPhoneReads_ReachesTheManifest_AndOneOnlyAMacReadsStaysOut()
    {
        var directory = Scratch();
        try
        {
            var plist = Path.Combine(directory, "Facts.plist");

            PhoneFactManifest.Write(Declaring, plist).Should().BeTrue();

            var written = File.ReadAllText(plist);
            written.Should().Contain("<key>NSHumanReadableCopyright</key>").And.Contain("<key>CFBundleDisplayName</key>");
            written.Should().NotContain("LSUIElement").And.NotContain("LSMinimumSystemVersion");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// A name the app states is written, though Apple's packaging has one of its own, and the three keys the
    /// project's file settles before the manifest is merged are left out: the app is compiled, signed and launched
    /// by those (found by the review of #878).
    /// </summary>
    [Fact]
    public void AFactTheProjectSettles_IsLeftOut()
    {
        var directory = Scratch();
        try
        {
            var assembly = Declares(directory, """
                [assembly: PhotonBundleKey("CFBundleDisplayName", "Acme Pro", PhotonBundleValueKind.Text)]
                [assembly: PhotonBundleKey("CFBundleIdentifier", "com.acme.other", PhotonBundleValueKind.Text)]
                [assembly: PhotonBundleKey("MinimumOSVersion", "18.0", PhotonBundleValueKind.Text)]
                [assembly: PhotonBundleKey("CFBundleExecutable", "Other", PhotonBundleValueKind.Text)]
                """);
            var plist = Path.Combine(directory, "Facts.plist");

            PhoneFactManifest.Write(assembly, plist).Should().BeTrue();

            Keys(plist).Should().Equal("CFBundleDisplayName");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// The lists and the facts are two files, because the facts are merged after an app's own Info.plist and win a key
    /// both hold, whole: a list among them replaced every scheme a package or the app's file had put there, and its
    /// sign-in's redirect no longer opened the app (found by the review of #878).
    /// </summary>
    [Fact]
    public void TheSchemesAndTheFacts_AreTwoFiles_SoNoListIsMergedLast()
    {
        var directory = Scratch();
        try
        {
            var lists = Path.Combine(directory, "Capabilities.plist");
            var facts = Path.Combine(directory, "Facts.plist");

            CapabilityManifest.Write(Declaring, lists).Should().BeTrue();
            PhoneFactManifest.Write(Declaring, facts).Should().BeTrue();

            Keys(lists).Should().BeEquivalentTo("CFBundleURLTypes", "CFBundleURLSchemes", "LSApplicationQueriesSchemes");
            Keys(facts).Should().BeEquivalentTo("CFBundleDisplayName", "NSHighResolutionCapable", "NSHumanReadableCopyright");
            File.ReadAllText(facts).Should().NotContain("<array>");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>With nothing stated the file is emptied, as the other one is: one left by an earlier build would go on
    /// saying what the app no longer does.</summary>
    [Fact]
    public void WithNoFactStated_TheFactsOfAnEarlierBuildAreEmptied()
    {
        var directory = Scratch();
        Directory.CreateDirectory(directory);
        try
        {
            var plist = Path.Combine(directory, "Facts.plist");
            File.WriteAllText(plist, "<plist><dict><key>CFBundleName</key></dict></plist>");

            PhoneFactManifest.Write(DeclaringNothing, plist).Should().BeFalse();

            Keys(plist).Should().BeEmpty();
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Every key a manifest holds, in the order it holds them.</summary>
    private static string[] Keys(string plist) =>
        System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(plist), "<key>([^<]+)</key>")
            .Select(match => match.Groups[1].Value).ToArray();

    /// <summary>An app's assembly holding <paramref name="declarations"/>, compiled into <paramref name="directory"/>.</summary>
    private static string Declares(string directory, string declarations)
    {
        Directory.CreateDirectory(directory);
        var assembly = Path.Combine(directory, "App.dll");
        var compilation = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("App",
            [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText($"""
                #pragma warning disable EQX0001
                using eQuantic.UI.Native.Hosting;
                {declarations}
                """)],
            ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
                .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                .Select(path => (Microsoft.CodeAnalysis.MetadataReference)TestReferences.Of(path))
                .Append(TestReferences.Of(typeof(eQuantic.UI.Native.Hosting.PhotonBundleKeyAttribute).Assembly.Location)),
            new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(Microsoft.CodeAnalysis.OutputKind.DynamicallyLinkedLibrary));
        using var output = File.Create(assembly);
        compilation.Emit(output).Success.Should().BeTrue();
        return assembly;
    }

    /// <summary>
    /// A text stated under a key the app's schemes fill stays out: the facts are merged last, so it would replace the
    /// list (found by the review of #878). The Mac's Info.plist keeps the same rule.
    /// </summary>
    [Fact]
    public void AFactUnderAKeyTheSchemesFill_DoesNotReplaceTheList()
    {
        var directory = Scratch();
        try
        {
            var assembly = Declares(directory, """
                [assembly: PhotonBundleKey("", "acme", PhotonBundleValueKind.UrlScheme)]
                [assembly: PhotonBundleKey("LSApplicationQueriesSchemes", "stated", PhotonBundleValueKind.Text)]
                [assembly: PhotonBundleKey("CFBundleURLTypes", "stated", PhotonBundleValueKind.Text)]
                [assembly: PhotonBundleKey("NSHumanReadableCopyright", "Acme", PhotonBundleValueKind.Text)]
                """);
            var plist = Path.Combine(directory, "Facts.plist");

            PhoneFactManifest.Write(assembly, plist).Should().BeTrue();

            Keys(plist).Should().Equal("NSHumanReadableCopyright");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void WithNoIdentifier_TheUrlTypeIsWrittenWithoutAName()
    {
        var directory = Scratch();
        try
        {
            var plist = Path.Combine(directory, "Capabilities.plist");

            CapabilityManifest.Write(Declaring, plist).Should().BeTrue();

            var written = File.ReadAllText(plist);
            written.Should().Contain("<key>CFBundleURLSchemes</key>");
            written.Should().NotContain("CFBundleURLName");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Apple's packaging rewrites the app's manifest whenever this file is newer than it, so a file
    /// touched on every build makes every build do that work. It is written when what it says
    /// changed, and left alone when it did not.
    /// </summary>
    [Fact]
    public void WrittenAgainWithNothingChanged_TheFileIsLeftAsItWas()
    {
        var directory = Scratch();
        try
        {
            var plist = Path.Combine(directory, "Capabilities.plist");
            CapabilityManifest.Write(Declaring, plist, "com.acme.app");
            var longAgo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(plist, longAgo);

            CapabilityManifest.Write(Declaring, plist, "com.acme.app").Should().BeTrue("it is still what the app declares");
            File.GetLastWriteTimeUtc(plist).Should().Be(longAgo);

            CapabilityManifest.Write(Declaring, plist, "com.acme.other");
            File.GetLastWriteTimeUtc(plist).Should().BeAfter(longAgo, "the identifier changed, so the file did");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// The SDK merges the file whenever it exists. Left by an earlier build, it went on answering a
    /// scheme (and asking for a permission) the app had stopped declaring. And removed, it left the app built
    /// before as it was: Apple's packaging writes the app's manifest again only when one of these files is newer
    /// (found by the review of #878, see <c>IosManifestTargetsTests</c>). So it stays, saying nothing, and is
    /// not touched again by the builds that follow.
    /// </summary>
    [Fact]
    public void WithNothingDeclared_AManifestFromAnEarlierBuildIsEmptied()
    {
        var directory = Scratch();
        Directory.CreateDirectory(directory);
        try
        {
            var plist = Path.Combine(directory, "Capabilities.plist");
            File.WriteAllText(plist, "<plist><dict><key>CFBundleURLTypes</key></dict></plist>");
            var longAgo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(plist, longAgo);

            CapabilityManifest.Write(DeclaringNothing, plist, "com.acme.app").Should().BeFalse();

            System.Xml.Linq.XDocument.Load(plist).Root!.Element("dict")!.HasElements.Should().BeFalse(
                "what it said is no longer what the app declares");
            File.GetLastWriteTimeUtc(plist).Should().BeAfter(longAgo, "the packaging looks for a newer file");

            File.SetLastWriteTimeUtc(plist, longAgo);
            CapabilityManifest.Write(DeclaringNothing, plist, "com.acme.app").Should().BeFalse();
            File.GetLastWriteTimeUtc(plist).Should().Be(longAgo, "it says what it said");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>A first build: nothing declared, and the directory the file would go in is not there
    /// yet. Removing "the file" must not be an error.</summary>
    [Fact]
    public void WithNothingDeclared_AndNoDirectoryYet_ThereIsNothingToDo()
    {
        var plist = Path.Combine(Scratch(), "obj", "Capabilities.plist");

        CapabilityManifest.Write(DeclaringNothing, plist).Should().BeFalse();

        Directory.Exists(Path.GetDirectoryName(plist)).Should().BeFalse();
    }

    private static int Occurrences(string text, string needle)
    {
        var count = 0;
        for (var at = text.IndexOf(needle, StringComparison.Ordinal); at >= 0;
             at = text.IndexOf(needle, at + needle.Length, StringComparison.Ordinal)) count++;
        return count;
    }
}
