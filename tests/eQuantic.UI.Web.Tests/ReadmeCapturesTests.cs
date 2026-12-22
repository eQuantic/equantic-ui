using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// The pictures the root <c>README.md</c> shows are captures of the samples, and a capture is taken
/// again when the screen it shows changes (#880).
/// <para>
/// A picture goes stale in silence: the sample's screen changes, the build stays green, and the
/// README goes on showing the screen as it was. So <c>assets/readme/captures.json</c> names, for each
/// picture, the files its screen is written in, with the digest each had when the picture was taken.
/// A file that changed fails here, naming the pictures it belongs to and the target of
/// <c>scripts/capture-readme.sh</c> that takes them again.
/// </para>
/// <para>
/// <c>EQ_UPDATE_README_CAPTURES=1</c> records the files as they are now. It is run AFTER the pictures
/// were taken again and looked at: recording alone makes the guard pass over a picture that still
/// shows the old screen, which is the failure this exists to stop.
/// </para>
/// <para>
/// What it does not see is a change to a component the screen places, since that is no file of the
/// sample: the digests hold the sample's own screens, and a redrawn button reaches the pictures the
/// next time one of them is taken.
/// </para>
/// <para>
/// A picture is read in two places, and each draws one form. GitHub draws a path in the repository
/// on every branch, in a fork and in the pull request that takes the picture again, and it drew
/// nothing on this change's own branch while the README named the pictures by their address on
/// <c>main</c>. nuget.org, where the README is every package's readme, draws nothing from a path:
/// it needs the full address. So README.md names a picture by its path, and a package's readme is
/// written when it packs, with each picture at the address of the release's own tag.
/// </para>
/// </summary>
public class ReadmeCapturesTests
{
    private const string Record = "assets/readme/captures.json";
    private const string Folder = "assets/readme";

    /// <summary>The one way README.md names a picture: a Markdown image that says what it shows, by
    /// the picture's path in the repository.</summary>
    private static readonly Regex Image = new(@"!\[[^\]\r\n]+\]\(assets/readme/(?<name>[A-Za-z0-9._-]+)\)");

    /// <summary>A floor against the vacuous pass: a README that lost its pictures and a record that
    /// lost its entries would agree with each other.</summary>
    private const int FewestPictures = 6;

    [Fact]
    public void EveryPictureTheReadmeShows_IsACaptureOnRecord_AndEveryCaptureIsShown()
    {
        var root = SdkProbe.RepoRoot();
        var readme = File.ReadAllText(Path.Combine(root, "README.md"));

        var shown = Image.Matches(readme)
            .Select(match => match.Groups["name"].Value)
            .Distinct()
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
        var captures = Captures(root);
        var recorded = captures.Select(capture => capture.Picture).OrderBy(name => name, StringComparer.Ordinal).ToList();
        var files = Pictures(root);
        var stills = captures.Where(capture => capture.Still is not null).Select(capture => capture.Still!);

        shown.Count.Should().BeGreaterThanOrEqualTo(FewestPictures,
            $"README.md shows its samples through the pictures in {Folder}");
        recorded.Should().Equal(shown,
            $"{Record} holds one entry for each picture README.md shows, and none it does not show");
        files.Should().Equal(recorded.Concat(stills).OrderBy(name => name, StringComparer.Ordinal),
            $"{Folder} holds the pictures on record, the still of each one that moves, and no other file");
    }

    /// <summary>
    /// Every picture is still, or it moves only on GitHub. One that moves starts by itself and goes on,
    /// and nuget.org gives an animated image no control to stop it, which fails the pause rule of
    /// WCAG 2.2.2 for anything that moves for more than five seconds. GitHub does give one: the tour
    /// of the dashboard's pages was a GIF that looped for good until that was read, and the hero of
    /// #2193 is one that stays (#2200). So a picture that moves is a GIF whose record names its still,
    /// the PNG of the same name, which every package's readme shows in its place. A PNG moves when it
    /// carries an animation chunk, <c>acTL</c>, before its first image data.
    /// </summary>
    [Fact]
    public void EveryPictureIsStill_OrAGifWhoseStillEveryPackageShows()
    {
        var root = SdkProbe.RepoRoot();

        Captures(root)
            .Where(capture => !IsStillPng(Path.Combine(root, Folder, capture.Picture)))
            .Where(capture => !(capture.Picture.EndsWith(".gif", StringComparison.Ordinal)
                && capture.Still == Path.ChangeExtension(capture.Picture, ".png")
                && IsStillPng(Path.Combine(root, Folder, capture.Still))))
            .Select(capture => capture.Picture)
            .Should().BeEmpty(
                $"every picture in {Folder} is a PNG that does not move, or a GIF whose record names its still, "
                + "the PNG of the same name: an animated one starts by itself, and on nuget.org nothing stops it");
        Captures(root)
            .Where(capture => capture.Still is not null && !IsStillPng(Path.Combine(root, Folder, capture.Still)))
            .Select(capture => capture.Still)
            .Should().BeEmpty("a still is a PNG that does not move");
    }

    /// <summary>
    /// Anything else that names the folder is a picture one of the two readers does not draw. A
    /// full address is tied to one branch. nuget.org shows a readme's HTML as text: on the page of
    /// 0.2.0-preview.61 the README's own <c>&lt;img src="https://img.shields.io/…"&gt;</c> badges
    /// are there as <c>&amp;lt;img src</c>. And a path written any other way is one the pack does
    /// not turn into an address.
    /// </summary>
    [Fact]
    public void TheReadmeNamesAPicture_OnlyAsAMarkdownImage_ByItsPathInTheRepository()
    {
        var readme = File.ReadAllText(Path.Combine(SdkProbe.RepoRoot(), "README.md"));

        Regex.Matches(Image.Replace(readme, string.Empty), @"\S*assets/readme\S*")
            .Select(match => match.Value)
            .Should().BeEmpty(
                "README.md names a picture one way, ![what it shows](assets/readme/<file>): GitHub draws "
                + "that path on every branch and in a fork, and a package's readme gets the full address "
                + "when it packs. A link, an <img>, a full address or a path written another way is not "
                + "drawn by one of the two");
    }

    /// <summary>
    /// The target every package packs its readme through, run as a pack runs it. What it writes is
    /// README.md byte for byte, but for each picture's path, which is the address of the picture at
    /// the release's tag.
    /// <para>
    /// The comparison is the point. The text was first handed to MSBuild's own tasks, and on macOS
    /// the README's one backslash was packed as a slash, with every picture's address right.
    /// </para>
    /// </summary>
    [Fact]
    public void APackagesReadme_IsTheReadme_WithEachPictureAtItsReleasesAddress()
    {
        var root = SdkProbe.RepoRoot();
        var scratch = Directory.CreateTempSubdirectory("eq-readme-").FullName;
        try
        {
            var written = Path.Combine(scratch, "README.md");
            // The project is the checkout's own, so its outputs go to the case's own folder (#2011).
            SdkProbe.Dotnet(null, null, "msbuild",
                Path.Combine("src", "eQuantic.UI.Primitives", "eQuantic.UI.Primitives.csproj"),
                "-nologo", "-v:m", "-t:WritePackageReadme",
                "-p:Version=9.9.9-probe", $"-p:EqPackageReadme={written}",
                $"-p:ArtifactsPath={Path.Combine(scratch, "artifacts")}");

            var readme = File.ReadAllText(Path.Combine(root, "README.md"));
            var expected = (File.ReadAllText(Path.Combine(root, "assets", "package-head.md")).TrimEnd()
                + readme[(readme.IndexOf(HeadEnds, StringComparison.Ordinal) + HeadEnds.Length)..]).Replace(
                "](assets/readme/",
                "](https://raw.githubusercontent.com/eQuantic/equantic-ui/v9.9.9-probe/assets/readme/");
            // Where the README shows a GIF, the package shows its still: nuget.org cannot stop one that moves.
            expected = Regex.Replace(expected,
                @"\]\((?<at>https://raw\.githubusercontent\.com/eQuantic/equantic-ui/v9\.9\.9-probe/assets/readme/[A-Za-z0-9._-]+)\.gif\)",
                match => "](" + match.Groups["at"].Value + ".png)");

            File.ReadAllText(written).Should().Be(expected,
                "a package's readme is README.md with each picture at the address of its release's tag, and each GIF's still in its place");
            File.ReadAllText(written).Should().NotContain(".gif)", "a package's readme shows no picture that moves");
            File.ReadAllBytes(written).AsSpan().SequenceEqual(Encoding.UTF8.GetBytes(expected)).Should().BeTrue(
                "the package's readme holds the README's own bytes, with no mark in front of them");
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    /// <summary>A readme whose head cannot be found fails the pack, naming what is missing: an IndexOf of -1
    /// cut it at its 30th character, and every package shipped half a tag (found by the review of #882).</summary>
    [Fact]
    public void AReadmeThatDoesNotSayWhereItsHeadEnds_FailsThePack()
    {
        var scratch = Directory.CreateTempSubdirectory("eq-readme-").FullName;
        try
        {
            var readme = Path.Combine(scratch, "README.md");
            File.WriteAllText(readme, "<p align=\"center\"><img src=\"assets/readme/a.png\"></p>\n\n# eQuantic.UI\n");
            var (exitCode, output, error) = SdkProbe.Run(null, null, "msbuild",
                Path.Combine("src", "eQuantic.UI.Primitives", "eQuantic.UI.Primitives.csproj"),
                "-nologo", "-v:m", "-t:WritePackageReadme", "-p:Version=9.9.9-probe",
                $"-p:EqRepositoryReadme={readme}", $"-p:EqPackageReadme={Path.Combine(scratch, "written.md")}",
                $"-p:ArtifactsPath={Path.Combine(scratch, "artifacts")}");

            exitCode.Should().NotBe(0, "a readme with no end to its head is no package's readme");
            (output + error).Should().Contain("does not say where its head ends");
            File.Exists(Path.Combine(scratch, "written.md")).Should().BeFalse();
        }
        finally
        {
            Directory.Delete(scratch, recursive: true);
        }
    }

    /// <summary>What ends the head GitHub draws, which a package's readme replaces.</summary>
    private const string HeadEnds = "<!-- end of the page's head -->";

    /// <summary>
    /// nuget.org shows a readme's HTML as text, so a package's page opened with tags (#882). Its head is
    /// Markdown, a file of its own beside the HTML one GitHub centres, and neither may say what the other
    /// does not: the same links, the same pictures, the same title and the same sentences.
    /// </summary>
    [Fact]
    public void APackagesHead_DrawsWithNoHtml_AndSaysWhatTheReadmesHeadSays()
    {
        var root = SdkProbe.RepoRoot();
        var readme = File.ReadAllText(Path.Combine(root, "README.md"));
        var html = readme[..readme.IndexOf(HeadEnds, StringComparison.Ordinal)];
        var markdown = File.ReadAllText(Path.Combine(root, "assets", "package-head.md"));

        markdown.Should().NotContain("<", "nuget.org shows a tag as text");
        static string[] Addresses(string text, string pattern) =>
            [.. Regex.Matches(text, pattern).Select(match => match.Groups[1].Value).Order(StringComparer.Ordinal)];
        Addresses(markdown, @"\]\(([^)]+)\)").Should().Equal(
            Addresses(html, "(?:href|src)=\"([^\"]+)\""), "the two heads hold the same links and pictures");
        static string Text(string text) => Regex.Replace(
            Regex.Replace(text, @"!\[[^\]]*\]\([^)]*\)|<[^>]+>|\[|\]\([^)]*\)|\*\*|^# |•", " ", RegexOptions.Multiline), @"\s+", " ").Trim();
        Text(markdown).Should().Be(Text(html), "the two heads say the same words");
    }

    [Fact]
    public void APictureIsTakenAgain_WhenAFileItsScreenIsWrittenInChanges()
    {
        var root = SdkProbe.RepoRoot();
        var captures = Captures(root);

        if (Environment.GetEnvironmentVariable("EQ_UPDATE_README_CAPTURES") == "1")
        {
            Write(root, captures);
            return;
        }

        var changed = new List<string>();
        foreach (var capture in captures)
        {
            capture.Sources.Should().NotBeEmpty($"{capture.Picture} names the files its screen is written in");
            foreach (var (source, digest) in capture.Sources)
            {
                var path = Path.Combine(root, source);
                if (!File.Exists(path))
                    changed.Add($"{capture.Picture} ({capture.Target}): {source} is gone");
                else if (Digest(path) != digest)
                    changed.Add($"{capture.Picture} ({capture.Target}): {source} changed");
            }
        }

        changed.Should().BeEmpty(
            "a picture in README.md shows a sample's screen as its files were when it was taken. Take the "
            + "picture again with ./scripts/capture-readme.sh <target> compose, look at it, then record the "
            + "files as they are with EQ_UPDATE_README_CAPTURES=1 on this test");
    }

    private sealed record Capture(string Picture, string Target, string? Still, IReadOnlyList<(string Source, string Digest)> Sources);

    /// <summary>The files of the folder but the record. A hidden file is the system's, not the
    /// repository's: a Mac writes .DS_Store into a folder somebody opened, and git ignores it.</summary>
    private static List<string> Pictures(string root) =>
        Directory.GetFiles(Path.Combine(root, Folder))
            .Select(path => Path.GetFileName(path))
            .Where(name => name != Path.GetFileName(Record) && !name.StartsWith('.'))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

    /// <summary>A PNG, read chunk by chunk up to its first image data, with no animation control
    /// chunk on the way.</summary>
    private static bool IsStillPng(string path)
    {
        ReadOnlySpan<byte> signature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];
        var bytes = File.ReadAllBytes(path);
        if (!bytes.AsSpan().StartsWith(signature)) return false;
        for (var at = signature.Length; at + 8 <= bytes.Length;)
        {
            var type = Encoding.ASCII.GetString(bytes, at + 4, 4);
            if (type == "acTL") return false;
            if (type == "IDAT") return true;
            at += 12 + BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(at));
        }
        return false;
    }

    private static List<Capture> Captures(string root)
    {
        var path = Path.Combine(root, Record);
        File.Exists(path).Should().BeTrue($"the README's pictures are on record at {Record}");
        var captures = JsonNode.Parse(File.ReadAllText(path))!["captures"]!.AsObject();
        return captures
            .Select(entry => new Capture(
                entry.Key,
                entry.Value!["target"]!.GetValue<string>(),
                entry.Value["still"]?.GetValue<string>(),
                entry.Value["sources"]!.AsObject()
                    .Select(source => (source.Key, source.Value!.GetValue<string>()))
                    .ToList()))
            .ToList();
    }

    /// <summary>The record again, with each file's digest as it is now and everything else as it
    /// was: the comment, the order, and which files belong to which picture.</summary>
    private static void Write(string root, IReadOnlyList<Capture> captures)
    {
        var path = Path.Combine(root, Record);
        var document = JsonNode.Parse(File.ReadAllText(path))!;
        foreach (var capture in captures)
        {
            var sources = document["captures"]![capture.Picture]!["sources"]!.AsObject();
            foreach (var (source, _) in capture.Sources)
                sources[source] = Digest(Path.Combine(root, source));
        }

        File.WriteAllText(path, FixtureJson.Write(document, FixtureJson.Readable));
    }

    private static string Digest(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
}
