using System.Xml.Linq;
using eQuantic.UI.Build;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The lists of an iPhone's manifest that both the app's own Info.plist and its C# fill (#2658). Apple's packaging takes
/// a list whole from the last manifest that holds it, so an app with a sign-in's scheme in its Info.plist was built
/// without the scheme it declared with <c>builder.Bundle.UrlScheme</c>, and a link to that one opened nothing.
/// </summary>
public sealed class ManifestListsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("eq-manifest-lists-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private const string SignIn =
        "<dict><key>CFBundleTypeRole</key><string>Editor</string><key>CFBundleURLName</key><string>sign &amp; in</string>"
        + "<key>CFBundleURLSchemes</key><array><string>msauth.com.acme.app</string><string>ACME</string></array></dict>";

    private static string Declared(params string[] schemes) =>
        "<dict><key>CFBundleURLName</key><string>com.acme.app</string><key>CFBundleURLSchemes</key><array>"
        + string.Concat(schemes.Select(scheme => $"<string>{scheme}</string>")) + "</array></dict>";

    /// <summary>The app's own entry goes through as it wrote it, and the declared one follows with what the app lacks.</summary>
    [Fact]
    public void ADeclaredScheme_JoinsTheOnesTheAppsInfoPlistLists_EachOnce()
    {
        var joined = Joined(
            Key("CFBundleURLTypes", SignIn), Key("CFBundleURLTypes", Declared("acme", "acme-beta")));

        joined.Should().Equal(("CFBundleURLTypes", SignIn + Declared("acme-beta")));
    }

    [Fact]
    public void AnAppWhoseInfoPlistListsEveryDeclaredScheme_KeepsItsList()
    {
        Joined(Key("CFBundleURLTypes", SignIn), Key("CFBundleURLTypes", Declared("acme"))).Should().BeEmpty(
            "the manifest Apple compiled already answers it, and an entry with no scheme says nothing");
    }

    [Fact]
    public void TheSchemesAnAppAsksAbout_AndWhatTheDeviceMustHave_AreJoinedToo()
    {
        var app = Key("LSApplicationQueriesSchemes", "<string>msauthv3</string><string>mailto</string>")
            + Key("UIRequiredDeviceCapabilities", "<string>nfc</string>");
        var declared = Key("LSApplicationQueriesSchemes", "<string>mailto</string><string>tel</string>")
            + Key("UIRequiredDeviceCapabilities", "<string>metal</string>");

        Joined(app, declared).Should().Equal(
            ("LSApplicationQueriesSchemes", "<string>msauthv3</string><string>mailto</string><string>tel</string>"),
            ("UIRequiredDeviceCapabilities", "<string>nfc</string><string>metal</string>"));
    }

    /// <summary>
    /// The orientations an app lists say which it does not turn to, so the SDK's portrait is not added to them. A list
    /// one side alone holds reaches the app by itself, and a value that is no list is nobody's to join.
    /// </summary>
    [Fact]
    public void NothingElseIsJoined()
    {
        var portrait = Key("UISupportedInterfaceOrientations", "<string>UIInterfaceOrientationPortrait</string>");
        var landscape = Key("UISupportedInterfaceOrientations", "<string>UIInterfaceOrientationLandscapeLeft</string>");
        var mail = Key("LSApplicationQueriesSchemes", "<string>mailto</string>");

        Joined(landscape, portrait).Should().BeEmpty();
        Joined("", mail).Should().BeEmpty();
        Joined(mail, "").Should().BeEmpty();
        Joined("<key>LSApplicationQueriesSchemes</key><string>mailto</string>", mail).Should().BeEmpty();
    }

    /// <summary>Apple also reads what the device must have as a dictionary, where <c>false</c> is a device that must not
    /// have it. The declared word goes in as the app's words do.</summary>
    [Theory]
    [InlineData("<key>nfc</key><true/>", "<key>nfc</key><true /><key>metal</key><true />")]
    [InlineData("<key>metal</key><false/><key>nfc</key><false/>", "<key>metal</key><true /><key>nfc</key><false />")]
    [InlineData("<key>metal</key><true/>", null)]
    public void WhatTheDeviceMustHave_SaidAsADictionary_HoldsTheDeclaredToo(string app, string? joined)
    {
        var lists = Joined($"<key>UIRequiredDeviceCapabilities</key><dict>{app}</dict>",
            Key("UIRequiredDeviceCapabilities", "<string>metal</string>"));

        lists.Select(list => list.Entries).Should().Equal(joined is null ? [] : [joined]);
    }

    /// <summary>
    /// A list the app stopped filling from two sides is taken out of the file and the file stays, as every partial
    /// manifest does: removed, it is no longer newer than the app, and the packaging keeps the one it wrote (#878).
    /// </summary>
    [Fact]
    public void AListOnlyOneSideStillFills_LeavesTheFileEmpty_AndAnAppThatNeverHadOneHasNoFile()
    {
        var (app, declared) = (Key("CFBundleURLTypes", SignIn), Key("CFBundleURLTypes", Declared("acme-beta")));
        Write("", declared).Should().BeFalse();
        File.Exists(Lists).Should().BeFalse();

        Write(app, declared).Should().BeTrue();
        var written = File.GetLastWriteTimeUtc(Lists);
        Write(app, declared).Should().BeTrue();
        File.GetLastWriteTimeUtc(Lists).Should().Be(written, "nothing changed, and a newer file costs the build a step");

        Write("", declared).Should().BeFalse();
        XDocument.Load(Lists).Root!.Element("dict")!.HasElements.Should().BeFalse();
    }

    [Fact]
    public void AnAppThatDeclaresNothing_HasNoDeclaredFile_AndIsLeftAsItIs() =>
        ManifestLists.Write(Plist("app.xml", Key("CFBundleURLTypes", SignIn)), [Path.Combine(_dir, "none.plist")], Lists)
            .Should().BeFalse();

    private string Lists => Path.Combine(_dir, "out", "Lists.plist");

    private bool Write(string app, string declared) =>
        ManifestLists.Write(Plist("app.xml", app), [Plist("declared.plist", declared)], Lists);

    /// <summary>Each list written for an app of <paramref name="app"/>, with its entries in one line.</summary>
    private (string Key, string Entries)[] Joined(string app, string declared)
    {
        if (File.Exists(Lists)) File.Delete(Lists);
        return Write(app, declared)
            ? [.. XDocument.Load(Lists).Root!.Element("dict")!.Elements("key").Select(key =>
                (key.Value, string.Concat(key.ElementsAfterSelf().First().Elements()
                    .Select(entry => entry.ToString(SaveOptions.DisableFormatting)))))]
            : [];
    }

    private static string Key(string key, string entries) => $"<key>{key}</key><array>{entries}</array>";

    /// <summary>A property list as plutil writes one, its document type included.</summary>
    private string Plist(string name, string body)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0"><dict>{body}</dict></plist>
            """);
        return path;
    }
}
