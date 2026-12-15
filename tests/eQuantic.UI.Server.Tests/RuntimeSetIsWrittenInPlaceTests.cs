using System.Security.Cryptography;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime's set is written into the folder the Server embeds and serves file by file, and a build that changed
/// nothing changes no file of it (#2416). The folder was emptied and written again on every build of the Server, which
/// hot reload's start runs, since its compiler asks MSBuild for eqc's arguments: every file was deleted and created
/// again, dotnet watch read that as files deleted and added and reloaded the projects, and hot reload degraded after it.
/// The set is built here with this tree's eqc and bun, as the Server's <c>BundleRuntime</c> builds it, twice into one
/// folder.
/// </summary>
public class RuntimeSetIsWrittenInPlaceTests
{
    [Fact]
    public void ASecondBuild_LeavesEveryFileTheSame_WritesAChangedOneAgain_AndRemovesOneTheSetDoesNotHold()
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
        var scratch = Path.Combine(root, "src", "eQuantic.UI.Runtime", "obj", "runtime-set-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var served = Path.Combine(work, "runtime");
            var source = Path.Combine(root, "src", "eQuantic.UI.Runtime", "src");
            var resources = Path.Combine(root, "src", "eQuantic.UI.Sdk", "Resources");
            // The twins' maps are the runtime's project's build output (#2164), which the Server's build wrote.
            var twinMaps = Path.Combine(root, "src", "eQuantic.UI.Runtime", "obj", "twin-maps");
            void Build()
            {
                var (code, output, error) = ChildProcess.Run("dotnet",
                    [eqc!, "runtime-set", "--bun", bun!, "--runtime-source", source, "--boot", Path.Combine(resources, "boot.ts"),
                        "--boot-dev", Path.Combine(resources, "boot.dev.ts"),
                        "--modules", Path.Combine(source, "shared", "components", "modules.generated.json"),
                        "--output", served, "--scratch", scratch, "--names-from", Path.Combine(root, "src"),
                        "--twin-maps", twinMaps],
                    TimeSpan.FromMinutes(5));
                code.Should().Be(0, $"eqc builds the runtime's set: {output}{error}");
            }

            Build();
            var first = Snapshot(served);
            first.Should().ContainKey("runtime.js").And.ContainKey("runtime.meta.json");
            var changed = Path.Combine(served, "runtime.js");
            File.AppendAllText(changed, "\n// changed after the build\n");
            var stale = Path.Combine(served, "chunks", "gone-00000000.js");
            File.WriteAllText(stale, "export {};\n");

            Build();
            var second = Snapshot(served);

            second.Keys.Should().BeEquivalentTo(first.Keys, "the set holds the files it held, and not one it no longer writes");
            second["runtime.js"].Bytes.Should().Be(first["runtime.js"].Bytes, "a file changed since the build is written again");
            foreach (var (path, file) in first.Where(pair => pair.Key != "runtime.js"))
                second[path].Should().Be(file,
                    $"{path} is the same bytes, so a build that changed nothing leaves it as it was, and dotnet watch sees no change");
        }
        finally
        {
            Directory.Delete(work, recursive: true);
            if (Directory.Exists(scratch)) Directory.Delete(scratch, recursive: true);
        }
    }

    /// <summary>Each file of <paramref name="folder"/>, by its path in it: a hash of its bytes, and when it was written.</summary>
    private static Dictionary<string, (string Bytes, DateTime Written)> Snapshot(string folder) =>
        Directory.GetFiles(folder, "*", SearchOption.AllDirectories).ToDictionary(
            file => Path.GetRelativePath(folder, file).Replace('\\', '/'),
            file => (Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))), File.GetLastWriteTimeUtc(file)),
            StringComparer.Ordinal);
}
