using FluentAssertions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime the Server serves at <c>@equantic/runtime</c> is a BUILD OUTPUT, and nothing else.
/// <para>
/// <c>BundleRuntime</c> writes the runtime's set into <c>wwwroot/runtime/</c> from
/// <c>eQuantic.UI.Sdk/Resources/boot.ts</c> before every build of the Server, and the assembly embeds
/// those files. The bundle was ALSO committed once, and the committed copy lagged the runtime's source
/// twice: a pull request that changed runtime TypeScript without happening to build this project
/// committed nothing, CI stayed green, and a Server serving the previous runtime shipped (#273). The
/// copy is gone rather than compared: with no committed bundle there is nothing that can lag.
/// </para>
/// <para>
/// The question is asked of the whole <c>wwwroot/</c>, never of today's paths alone: when the set moved
/// into <c>wwwroot/runtime/</c> (#2260), a tree built before it still held <c>runtime.js</c>,
/// <c>runtime.dev.js</c> and their maps at <c>wwwroot/</c> itself, and a pull request committed the four
/// while this guard, which asked only about the new folder, passed (#2277).
/// </para>
/// </summary>
public class ServedRuntimeIsABuildOutputTests
{
    private const string Bundle = "src/eQuantic.UI.Server/wwwroot/runtime/runtime.js";
    private const string Folder = "src/eQuantic.UI.Server/wwwroot/runtime";
    private const string WebRoot = "src/eQuantic.UI.Server/wwwroot";

    /// <summary>The names a bundle of the runtime has had beside the folder, and may have again in a
    /// tree built before a layout moved: <c>runtime.js</c>, <c>runtime.dev.js</c> and their maps.</summary>
    private static readonly string[] EarlierLayout =
    [
        $"{WebRoot}/runtime.js",
        $"{WebRoot}/runtime.js.map",
        $"{WebRoot}/runtime.dev.js",
        $"{WebRoot}/runtime.dev.js.map",
    ];

    [Fact]
    public void The_served_runtime_is_embedded_from_the_bundle_this_build_wrote()
    {
        var served = new ServedRuntime();
        var copy = served.Bytes("runtime.js");

        copy.Length.Should().BeGreaterThan(0);
        File.ReadAllBytes(Path.Combine(Repository.Root(), Bundle)).Should().Equal(copy,
            "the embedded runtime is the file BundleRuntime wrote in this build, not one written by some earlier one");
        // And every file of the set, the manifest the set's hash is read from included.
        var folder = Path.Combine(Repository.Root(), Folder);
        foreach (var file in Directory.GetFiles(folder, "*.js", SearchOption.AllDirectories))
            served.Bytes(Path.GetRelativePath(folder, file).Replace('\\', '/')).Should().Equal(File.ReadAllBytes(file),
                $"{file} is embedded as this build wrote it");
    }

    [Fact]
    public void The_served_runtime_is_never_committed()
    {
        var root = Repository.Root();

        Git(root, "ls-files", "--", Bundle).Should().BeEmpty(
            "the bundle is rebuilt on every Server build, and a committed copy is exactly what lagged the runtime's source (#273)");
        Git(root, "ls-files", "--", Folder).Should().BeEmpty("no file of the set is committed either");
        Git(root, "check-ignore", "--", Bundle).Trim().Should().Be(Bundle,
            ".gitignore keeps the build's output out of a `git add .`");
    }

    [Fact]
    public void No_bundle_or_map_is_committed_anywhere_under_the_servers_web_root()
    {
        var root = Repository.Root();

        // Nothing under the Server's wwwroot is written by hand: every script and map there is a bundle,
        // a module or a chunk of the runtime, whatever it is named.
        var listed = ChildProcess.Git(["ls-files", "--", WebRoot], TimeSpan.FromMinutes(1), root);
        listed.ExitCode.Should().Be(0, "an answer git failed to give is not an empty one: {0}", listed.Error);
        var tracked = listed.Output
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(path => path.EndsWith(".js", StringComparison.Ordinal) || path.EndsWith(".map", StringComparison.Ordinal))
            .ToList();
        tracked.Should().BeEmpty(
            "a script or a map under the Server's wwwroot is a build output wherever it stands, and #2267 committed the earlier layout's four while the folder's question passed (#2277)");

        Git(root, ["check-ignore", "--", .. EarlierLayout]).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Should().BeEquivalentTo(EarlierLayout, ".gitignore keeps the earlier layout's bundles out of a `git add .` too");
    }

    /// <summary>git in <paramref name="root"/>, each argument passed as one. A minute for a question
    /// git answers in milliseconds: a git that hangs fails the case rather than holding the test host
    /// (#971).</summary>
    private static string Git(string root, params string[] arguments) =>
        ChildProcess.Git(arguments, TimeSpan.FromMinutes(1), root).Output;
}
