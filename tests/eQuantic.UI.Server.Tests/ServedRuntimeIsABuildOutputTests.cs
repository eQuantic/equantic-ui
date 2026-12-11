using FluentAssertions;

namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The runtime the Server serves at <c>@equantic/runtime</c> is a BUILD OUTPUT, and nothing else.
/// <para>
/// <c>BundleRuntime</c> writes <c>wwwroot/runtime.js</c> from <c>eQuantic.UI.Sdk/Resources/boot.ts</c>
/// before every build of the Server, and the assembly embeds that file. It was ALSO committed, and
/// the committed copy lagged the runtime's source twice: a pull request that changed runtime
/// TypeScript without happening to build this project committed nothing, CI stayed green, and a
/// Server serving the previous runtime shipped (#273). The copy is gone rather than compared: with
/// no committed bundle there is nothing that can lag.
/// </para>
/// </summary>
public class ServedRuntimeIsABuildOutputTests
{
    private const string Bundle = "src/eQuantic.UI.Server/wwwroot/runtime/runtime.js";
    private const string Folder = "src/eQuantic.UI.Server/wwwroot/runtime";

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

    /// <summary>git in <paramref name="root"/>, each argument passed as one. A minute for a question
    /// git answers in milliseconds: a git that hangs fails the case rather than holding the test host
    /// (#971).</summary>
    private static string Git(string root, params string[] arguments) =>
        ChildProcess.Git(arguments, TimeSpan.FromMinutes(1), root).Output;
}
