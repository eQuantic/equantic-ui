using System.IO.Compression;
using System.Text.Json;
using FluentAssertions;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// A local NuGet feed of empty packages, and a private package cache beside it, for a case that restores a consumer
/// of an SDK copied as its package is laid out: the SDK references its own packages (and an app its opt-in ones), none
/// of which exists in a feed a test may use, so each id gets an empty package at the version asked for. Restoring from
/// it is a real restore, and it proves what NuGet resolves without a network and without the shared cache.
/// </summary>
internal sealed class FakeFeed : IDisposable
{
    private readonly string _feed = Directory.CreateTempSubdirectory("eq-feed-").FullName;

    /// <summary>The folder restore writes its packages into, the test's own.</summary>
    public string Packages { get; } = Directory.CreateTempSubdirectory("eq-pkgs-").FullName;

    /// <summary>The <c>nuget.config</c> that names this feed alone.</summary>
    public (string File, string Text) NuGetConfig =>
        ("nuget.config", $"""<configuration><packageSources><clear /><add key="feed" value="{_feed}" /></packageSources></configuration>""");

    /// <summary>An empty package of <paramref name="id"/> at <paramref name="version"/>, once, and with the files
    /// <paramref name="files"/> names (the entry in the package, and the file it is read from) when it has any.</summary>
    public void Add(string id, string version, IReadOnlyDictionary<string, string>? files = null)
    {
        var path = Path.Combine(_feed, $"{id}.{version}.nupkg");
        if (File.Exists(path)) return;
        using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var writer = new StreamWriter(archive.CreateEntry($"{id}.nuspec").Open()))
            writer.Write($"""<?xml version="1.0"?><package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd"><metadata><id>{id}</id><version>{version}</version><authors>t</authors><description>t</description></metadata></package>""");
        if (files is null)
        {
            using var placeholder = new StreamWriter(archive.CreateEntry("lib/net10.0/_._").Open());
        }
        foreach (var (entry, source) in files ?? new Dictionary<string, string>())
            archive.CreateEntryFromFile(source, entry);
        using (var writer = new StreamWriter(archive.CreateEntry("[Content_Types].xml").Open()))
            writer.Write("""<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="nuspec" ContentType="application/octet" /><Default Extension="_" ContentType="application/octet" /><Default Extension="xml" ContentType="application/octet" /><Default Extension="dll" ContentType="application/octet" /><Default Extension="marker" ContentType="application/octet" /></Types>""");
    }

    /// <summary>An empty package, at <paramref name="version"/>, for each <c>eQuantic.UI</c> id <paramref name="consumer"/>
    /// references except <paramref name="except"/>: what the SDK brings with every app.</summary>
    public void AddWhatTheSdkReferences(SdkConsumer consumer, string version, string except = "")
    {
        var (listed, listing) = consumer.Msbuild(null, "-getItem:PackageReference");
        listed.Should().Be(0, listing);
        using var items = JsonDocument.Parse(listing[listing.IndexOf('{')..]);
        foreach (var item in items.RootElement.GetProperty("Items").GetProperty("PackageReference").EnumerateArray())
        {
            var id = item.GetProperty("Identity").GetString()!;
            if (id.StartsWith("eQuantic.UI.", StringComparison.OrdinalIgnoreCase) && !id.Equals(except, StringComparison.OrdinalIgnoreCase))
                Add(id, version);
        }
    }

    /// <summary>A package of <paramref name="id"/> that holds a real assembly compiled from <paramref name="source"/>, for a
    /// case that uses a type of it (a project that references the one that references the package must still see it).</summary>
    public void AddLibrary(string id, string version, string source)
    {
        var root = Directory.CreateTempSubdirectory("eq-feed-lib-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(root, id + ".csproj"),
                """<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>""");
            File.WriteAllText(Path.Combine(root, "Source.cs"), source);
            var (exitCode, output, error) = ChildProcess.Dotnet(
                ["build", Path.Combine(root, id + ".csproj"), "-nologo", "-o", Path.Combine(root, "built"), "-p:UseSharedCompilation=false"],
                TimeSpan.FromMinutes(5), SdkProbe.RepoRoot());
            exitCode.Should().Be(0, output + error);
            Add(id, version, new Dictionary<string, string> { [$"lib/net10.0/{id}.dll"] = Path.Combine(root, "built", id + ".dll") });
        }
        finally
        {
            try { Directory.Delete(root, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }

    public void Dispose()
    {
        foreach (var folder in new[] { _feed, Packages })
        {
            try { Directory.Delete(folder, recursive: true); }
            catch (IOException) { /* a temp dir */ }
        }
    }
}
