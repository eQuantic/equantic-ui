using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime's set is written into the folder the Server embeds and serves file by file, and a build that changed
/// nothing changes no file of it (#2416). The folder was emptied and written again on every build of the Server, which
/// hot reload's start runs, since its compiler asks MSBuild for eqc's arguments: every file was deleted and created
/// again, dotnet watch read that as files deleted and added and reloaded the projects, and hot reload degraded after it.
/// The set is built here with this tree's eqc and bun, as the Server's <c>BundleRuntime</c> builds it, into one folder.
/// </summary>
public class RuntimeSetIsWrittenInPlaceTests
{
    [Fact]
    public void ASecondBuild_LeavesEveryFileTheSame_WritesAChangedOneAgain_AndRemovesOneTheSetDoesNotHold() =>
        WithTheSet((served, _, build) =>
        {
            build();
            var first = Snapshot(served);
            first.Should().ContainKey("runtime.js").And.ContainKey("runtime.meta.json");
            var changed = Path.Combine(served, "runtime.js");
            File.AppendAllText(changed, "\n// changed after the build\n");
            var stale = Path.Combine(served, "chunks", "gone-00000000.js");
            File.WriteAllText(stale, "export {};\n");
            var emptied = Directory.CreateDirectory(Path.Combine(served, "gone")).FullName;
            File.WriteAllText(Path.Combine(emptied, "gone.js"), "export {};\n");

            build();
            var second = Snapshot(served);

            second.Keys.Should().BeEquivalentTo(first.Keys, "the set holds the files it held, and not one it no longer writes");
            Directory.Exists(emptied).Should().BeFalse("a folder the set holds no file in goes with its last file");
            second["runtime.js"].Bytes.Should().Be(first["runtime.js"].Bytes, "a file changed since the build is written again");
            foreach (var (path, file) in first.Where(pair => pair.Key != "runtime.js"))
                second[path].Should().Be(file,
                    $"{path} is the same bytes, so a build that changed nothing leaves it as it was, and dotnet watch sees no change");
        });

    /// <summary>
    /// Bun writes the metafile's inputs in the order it read them, which moves from one build to the next, so a metafile
    /// written as bun wrote it changed on a build that changed nothing, and that one file was enough for dotnet watch to
    /// reload the projects. Two builds in a row may read in the same order, so the second build above does not hold this:
    /// the served metafile says what bun's says, with every object's members in order of their names.
    /// </summary>
    [Fact]
    public void TheMetafile_SaysWhatBunsSays_WithEveryObjectsMembersInOrderOfTheirNames() =>
        WithTheSet((served, scratch, build) =>
        {
            build();
            var written = JsonNode.Parse(File.ReadAllText(Path.Combine(served, "runtime.meta.json")));
            var bunWrote = JsonNode.Parse(File.ReadAllText(Path.Combine(scratch, "runtime.meta.json")));

            JsonNode.DeepEquals(written, bunWrote).Should().BeTrue(
                "the served metafile holds every member bun wrote, with the same values, and every array in bun's order");
            OutOfOrder(written, "$").Should().BeEmpty("every object's members are written in order of their names");
        });

    /// <summary>
    /// A scratch folder inside the served one is no file of the set, so it goes with what the set does not hold, and only
    /// after the set's files are written from it: the served folder still holds the whole set, as it did when it was
    /// emptied before every build.
    /// </summary>
    [Fact]
    public void AScratchFolderInsideTheServedOne_LeavesTheWholeSetServed() =>
        WithTheSet((served, scratch, build) =>
        {
            for (var round = 1; round <= 2; round++)
            {
                build();
                File.Exists(Path.Combine(served, "runtime.js")).Should().BeTrue($"build {round} serves the core");
                File.Exists(Path.Combine(served, "runtime.modules.json")).Should().BeTrue($"build {round} serves the manifest");
                Directory.Exists(scratch).Should().BeFalse($"build {round} serves nothing of its scratch folder");
            }
        }, scratchInsideServed: true);

    /// <summary>
    /// Runs <paramref name="test"/> with a served folder, the scratch folder, and a build of the set into the one through the
    /// other, by this tree's eqc and bun, handed the arguments the Server's <c>BundleRuntime</c> hands it. With
    /// <paramref name="scratchInsideServed"/>, the scratch folder is a folder of the served one.
    /// </summary>
    private static void WithTheSet(Action<string, string, Action> test, bool scratchInsideServed = false)
    {
        var root = Repository.Root();
        var bun = EmbeddedBun.Program(root);
        bun.Should().NotBeNull("the SDK ships a bun for this machine, which bundles the set");
        var eqc = new[] { "Debug", "Release" }
            .Select(configuration => Path.Combine(root, "src", "eQuantic.Build", "bin", configuration, "net10.0", "eqc.dll"))
            .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        eqc.Should().NotBeNull("the Server's build built eqc, which builds the set");
        var work = Directory.CreateTempSubdirectory("eq-runtime-set-").FullName;
        // The entries are written beside the runtime's source, as the Server's build writes them: they import the boot and
        // the twins by paths relative to their folder, which a temporary folder on another volume, or behind a link, does
        // not resolve.
        var beside = Path.Combine(root, "src", "eQuantic.UI.Runtime", "obj", "runtime-set-tests", Guid.NewGuid().ToString("N"));
        var served = scratchInsideServed ? beside : Path.Combine(work, "runtime");
        var scratch = scratchInsideServed ? Path.Combine(beside, "obj", "runtime-set") : beside;
        try
        {
            var source = Path.Combine(root, "src", "eQuantic.UI.Runtime", "src");
            var resources = Path.Combine(root, "src", "eQuantic.UI.Sdk", "Resources");
            // The twins' maps are the runtime's project's build output (#2164), which the Server's build wrote.
            var twinMaps = Path.Combine(root, "src", "eQuantic.UI.Runtime", "obj", "twin-maps");
            test(served, scratch, () =>
            {
                var (code, output, error) = ChildProcess.Run("dotnet",
                    [eqc!, "runtime-set", "--bun", bun!, "--runtime-source", source, "--boot", Path.Combine(resources, "boot.ts"),
                        "--boot-dev", Path.Combine(resources, "boot.dev.ts"),
                        "--modules", Path.Combine(source, "shared", "components", "modules.generated.json"),
                        "--output", served, "--scratch", scratch, "--names-from", Path.Combine(root, "src"),
                        "--twin-maps", twinMaps],
                    TimeSpan.FromMinutes(5));
                code.Should().Be(0, $"eqc builds the runtime's set: {output}{error}");
            });
        }
        finally
        {
            Directory.Delete(work, recursive: true);
            if (Directory.Exists(beside)) Directory.Delete(beside, recursive: true);
        }
    }

    /// <summary>The path of each object under <paramref name="node"/> whose members are not in order of their names.</summary>
    private static IEnumerable<string> OutOfOrder(JsonNode? node, string path) => node switch
    {
        JsonObject members => (members.Select(member => member.Key).SequenceEqual(members.Select(member => member.Key).Order(StringComparer.Ordinal))
                ? []
                : new[] { path })
            .Concat(members.SelectMany(member => OutOfOrder(member.Value, $"{path}.{member.Key}"))),
        JsonArray items => items.SelectMany((item, index) => OutOfOrder(item, $"{path}[{index}]")),
        _ => [],
    };

    /// <summary>Each file of <paramref name="folder"/>, by its path in it: a hash of its bytes, and when it was written.</summary>
    private static Dictionary<string, (string Bytes, DateTime Written)> Snapshot(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(
            file => Path.GetRelativePath(folder, file).Replace('\\', '/'),
            file => (Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))), File.GetLastWriteTimeUtc(file)),
            StringComparer.Ordinal);
}
