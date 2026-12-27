namespace eQuantic.UI.Server.Tests;

/// <summary>
/// This tree's <c>eqc runtime-set</c>, handed the arguments the Server's <c>BundleRuntime</c> hands it, into a served
/// folder from a scratch one: the run the tests of how the set is written start, as a build would.
/// </summary>
internal static class RuntimeSetRun
{
    /// <summary>The program and the arguments of a run writing into <paramref name="served"/> from
    /// <paramref name="scratch"/>, with the eqc and the bun the Server's build used, or <paramref name="bun"/> in its
    /// place.</summary>
    public static IReadOnlyList<string> Arguments(string served, string scratch, string? bun = null)
    {
        var root = Repository.Root();
        bun ??= EmbeddedBun.Program(root);
        bun.Should().NotBeNull("the SDK ships a bun for this machine, which bundles the set");
        var eqc = new[] { "Debug", "Release" }
            .Select(configuration => Path.Combine(root, "src", "eQuantic.Build", "bin", configuration, "net10.0", "eqc.dll"))
            .Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
        eqc.Should().NotBeNull("the Server's build built eqc, which builds the set");
        var source = Path.Combine(root, "src", "eQuantic.UI.Runtime", "src");
        var resources = Path.Combine(root, "src", "eQuantic.UI.Sdk", "Resources");
        // The twins' maps are the runtime's project's build output (#2164), which the Server's build wrote.
        var twinMaps = Path.Combine(root, "src", "eQuantic.UI.Runtime", "obj", "twin-maps");
        return [eqc!, "runtime-set", "--bun", bun!, "--runtime-source", source, "--boot", Path.Combine(resources, "boot.ts"),
            "--boot-dev", Path.Combine(resources, "boot.dev.ts"),
            "--modules", Path.Combine(source, "shared", "components", "modules.generated.json"),
            "--output", served, "--scratch", scratch, "--names-from", Path.Combine(root, "src"), "--twin-maps", twinMaps];
    }

    /// <summary>
    /// A scratch folder beside the runtime's source, as the Server's build writes its entries there: they import the
    /// boot and the twins by paths relative to their folder, which a temporary folder on another volume, or behind a
    /// link, does not resolve. The caller removes it.
    /// </summary>
    public static string ScratchBesideTheSource() =>
        Path.Combine(Repository.Root(), "src", "eQuantic.UI.Runtime", "obj", "runtime-set-tests", Guid.NewGuid().ToString("N"));

    /// <summary>Writes the set into <paramref name="served"/> from <paramref name="scratch"/>, and holds the run to
    /// succeeding.</summary>
    public static void Build(string served, string scratch)
    {
        var (code, output, error) = ChildProcess.Run("dotnet", Arguments(served, scratch), TimeSpan.FromMinutes(5));
        code.Should().Be(0, $"eqc builds the runtime's set: {output}{error}");
    }
}
