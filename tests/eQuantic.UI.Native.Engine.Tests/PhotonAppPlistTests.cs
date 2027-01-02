using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The keys the SDK merges into every iOS app's Info.plist, read from the file the SDK ships. An app
/// author never sees this file, so nothing else would notice a key going: the app would build, and
/// the first sign would be a phone that refuses to launch it (#796).
/// </summary>
public class PhotonAppPlistTests
{
    private static readonly XElement Root = Load("PhotonApp.plist");

    /// <summary>
    /// Built with the iOS 27 SDK, an app without the scene life cycle does not launch (TN3187), and an
    /// app on Xcode 27 is built with that SDK whichever .NET pack resolves.
    /// </summary>
    [Fact]
    public void EveryIosAppDeclaresTheSceneLifeCycle()
    {
        var manifest = Value(Root, "UIApplicationSceneManifest");
        manifest.Should().NotBeNull("without the scene manifest an app built with the iOS 27 SDK does not launch");
        manifest!.Name.LocalName.Should().Be("dict");

        var multiple = Value(manifest, "UIApplicationSupportsMultipleScenes");
        multiple.Should().NotBeNull("a manifest that leaves it out leaves the answer to UIKit");
        multiple!.Name.LocalName.Should().Be("false",
            "Photon draws one window, and the shell keeps one screen for the process");
    }

    /// <summary>
    /// The delegate class is answered in C# by the shell's app delegate, where the compiler checks the
    /// type it names. A class NAME here would be a second answer, a string nothing checks.
    /// </summary>
    [Fact]
    public void TheSceneDelegateIsNamedInCodeNotInThePlist()
    {
        var manifest = Value(Root, "UIApplicationSceneManifest");
        manifest.Should().NotBeNull();
        Value(manifest!, "UISceneConfigurations").Should().BeNull(
            "PhotonAppDelegate.GetConfiguration names the scene delegate with typeof");
    }

    [Fact]
    public void TheLaunchScreenIsDeclared()
    {
        var launchScreen = Value(Root, "UILaunchScreen");
        launchScreen.Should().NotBeNull("without UILaunchScreen iOS runs the app in a compatibility window");
        launchScreen!.Name.LocalName.Should().Be("dict");
    }

    /// <summary>
    /// A partial manifest wins over the app's own Info.plist, and a list goes whole: an app that listed the landscape
    /// orientations was built upright only (#2658). So the lists are in a file of their own, which overwrites nothing
    /// (<c>NativeSdkEvaluationTests</c> reads that off the project).
    /// </summary>
    [Fact]
    public void AListAnAppMayStateItsOwnWay_IsInTheFileThatOverwritesNothing()
    {
        Root.Elements("array").Should().BeEmpty();
        Load("PhotonDefaults.plist").Elements("array").Select(list => ((XElement)list.PreviousNode!).Value)
            .Should().Equal("UIRequiredDeviceCapabilities", "UISupportedInterfaceOrientations");
    }

    /// <summary>
    /// The menu of the text a finger selected is UIKit's, and so are its words (#3432). UIKit writes them in a language the
    /// bundle says it has, and an app's strings are .NET's, so its bundle says none: the menu read "Cut" on a phone in
    /// Portuguese.
    /// </summary>
    [Fact]
    public void WhatTheSystemWrites_IsInTheLanguageOfThePhone()
    {
        Value(Load("PhotonDefaults.plist"), "CFBundleAllowMixedLocalizations")!.Name.LocalName.Should().Be("true");
        Value(Root, "CFBundleAllowMixedLocalizations").Should().BeNull("an app that says otherwise keeps what it says");
    }

    /// <summary>The element after a key in a plist dictionary, or null when the key is absent.</summary>
    private static XElement? Value(XElement dict, string key) =>
        dict.Elements("key").FirstOrDefault(element => element.Value == key)?.ElementsAfterSelf().FirstOrDefault();

    private static XElement Load(string name)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Directory.Build.props")))
            dir = dir.Parent;
        dir.Should().NotBeNull("the test reads the plist the SDK ships, so it has to find the tree");

        var path = Path.Combine(dir!.FullName, "src", "eQuantic.UI.Sdk.Native", "Sdk", name);
        var document = XDocument.Load(path);
        return document.Root!.Element("dict")!;
    }
}
