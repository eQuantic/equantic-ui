using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The engine inside a server's process keeps what it holds (#2587): a request it refuses leaves the project another one
/// opened, and the page it draws is handed none of the variables of the server's process.
/// </summary>
public sealed class AServersEngineKeepsWhatItHoldsTests : IDisposable
{
    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    private DesignSession Session()
    {
        var session = new DesignSession(Options.Create(new DesignEngineOptions { Roots = { _probe.Directory } }));
        session.Initialize(_probe.Directory, _probe.RefsFile, generatedDir: null);
        return session;
    }

    private static string Page(string body) => $$"""
        using eQuantic.UI.Primitives;

        public sealed class Probe : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                {{body}}
            }
        }
        """;

    [Fact]
    public void ThePageAFrameRuns_ReadsNoVariableOfTheEnginesProcess()
    {
        var name = "EQ_TEST_SECRET_" + Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable(name, "a-connection-string");
        try
        {
            var frame = Session().RenderNative(_probe.Page,
                // From its constructor: a Build that throws is contained, and drawn as the panel that says so.
                Page("return new Text(\"unread\", TypeRole.BodyM);").Replace("public override",
                    $"public Probe() => throw new System.Exception(\"read:\" + (System.Environment.GetEnvironmentVariable(\"{name}\") ?? \"nothing\"));\n    public override"),
                100, 100, density: null);

            frame.Success.Should().BeFalse();
            frame.Reason.Should().Contain("read:nothing", "the page ran, and was handed none of the server's variables");
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(100, -1)]
    [InlineData(PhotonRendererProcess.LargestSide + 1, 100)]
    public void AFrameOfNoSizeOrOfTooMuch_IsRefused(int width, int height) =>
        Session().RenderNative(_probe.Page, ProbeProject.Source, width, height, density: null)
            .Reason.Should().Contain($"{width}x{height}");

    [Fact]
    public void AProjectThatCannotBeOpened_LeavesTheOneThatWas()
    {
        var session = Session();
        var empty = Directory.CreateDirectory(Path.Combine(_probe.Directory, "Empty")).FullName;

        var open = () => session.Initialize(empty, refsFile: null, generatedDir: null);

        open.Should().Throw<InvalidOperationException>().WithMessage("*references*");
        session.Compile(_probe.Page, ProbeProject.Source).Success.Should().BeTrue();
        session.RenderNative(_probe.Page, ProbeProject.Source, 100, 100, density: null).Success.Should().BeTrue();
    }

    [Fact]
    public void AReferenceListThatIsTheRootItself_IsRefused()
    {
        var open = () => Session().Initialize(_probe.Directory, refsFile: _probe.Directory, generatedDir: null);

        open.Should().Throw<InvalidOperationException>().WithMessage("*'refsFile'*outside the directories*",
            "what is read beside the list would be the folder above the root");
    }

    [Fact]
    public void ARequestNoOperationAnswers_LeavesTheBuffersOpen()
    {
        var session = Session();
        var unsaved = Path.Combine(_probe.Directory, "Screens", "Unsaved.cs");
        session.SyncBuffers([new OpenBuffer(unsaved, "public static class OnlyUnsaved { }")]);

        new DesignEngine(session, []).Handle(new DesignRequest(1, "nothing", new DesignParams { Buffers = [] }))
            .Error.Should().Contain("unknown method 'nothing'");

        session.Compilation!.GetTypeByMetadataName("OnlyUnsaved").Should().NotBeNull();
    }

    /// <summary>A package's assemblies live outside every root, so the list's are read where they are. One on the network is
    /// refused on Windows, where asking for it reaches the server it names; elsewhere the same text is a path of this machine.</summary>
    [Fact]
    public void AReferenceOnTheNetwork_IsRefusedWhereItReachesTheNetwork()
    {
        var list = Path.Combine(_probe.Directory, "obj", "network.refs.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(list)!);
        File.WriteAllLines(list, [.. File.ReadAllLines(_probe.RefsFile), @"\\eq-no-such-host.invalid\share\Library.dll"]);
        var session = Session();

        var open = () => session.Initialize(_probe.Directory, list, generatedDir: null);

        if (OperatingSystem.IsWindows()) open.Should().Throw<InvalidOperationException>().WithMessage("*'refsFile'*eq-no-such-host*");
        else open.Should().NotThrow();
    }

    [Fact]
    public void AProjectOpenedAgain_ForgetsTheBuffersOfTheLast()
    {
        var session = Session();
        var unsaved = Path.Combine(_probe.Directory, "Screens", "Unsaved.cs");
        session.SyncBuffers([new OpenBuffer(unsaved, "public static class OnlyUnsaved { }")]);
        session.Compilation!.GetTypeByMetadataName("OnlyUnsaved").Should().NotBeNull();

        session.Initialize(_probe.Directory, _probe.RefsFile, generatedDir: null);
        session.Compilation!.GetTypeByMetadataName("OnlyUnsaved").Should().BeNull();

        session.SyncBuffers([new OpenBuffer(unsaved, "public static class OnlyUnsaved { }")]);
        session.Compilation!.GetTypeByMetadataName("OnlyUnsaved").Should().NotBeNull("the same buffers, sent again, are read again");
    }

    [Fact]
    public void AnOperationAHostAdds_IsHandedNoPathOutsideTheRoots_AndCanAskOfItsOwn()
    {
        using var container = new ServiceCollection().AddDesignEngine(options => options.Roots.Add(_probe.Directory))
            .AddSingleton<IDesignOperation, AllowsOperation>().BuildServiceProvider();
        var engine = container.GetRequiredService<DesignEngine>();
        var outside = Path.Combine(Path.GetTempPath(), "eq-elsewhere", "Secret.cs");
        DesignRequest Asking(string file) => System.Text.Json.JsonSerializer.Deserialize<DesignRequest>(
            $$$"""{"id":4,"method":"allows","params":{"file":{{{System.Text.Json.JsonSerializer.Serialize(file)}}}}}""")!;

        engine.Handle(new DesignRequest(3, "allows", new DesignParams { Path = outside })).Error.Should().Contain("'path'");
        engine.Handle(new DesignRequest(5, "allows", new DesignParams { Buffers = [new OpenBuffer(outside, "")] })).Error
            .Should().Contain("'buffers'", "with no project open the session reads no buffer, and the operation still would");
        engine.Handle(Asking(outside)).Result.Should().Be(false);
        engine.Handle(Asking(_probe.Page)).Result.Should().Be(true);
    }

    [Theory]
    [InlineData(@"\\server\share\Page.cs", "server")]
    [InlineData("//server/share/Page.cs", "server")]
    [InlineData(@"\\?\UNC\server\share\Page.cs", "server")]
    [InlineData(@"\\.\unc\server\share\Page.cs", "server")]
    [InlineData(@"\??\UNC\server\share\Page.cs", "server")]
    [InlineData(@"\\?\C:\work\Page.cs", "?")]
    [InlineData(@"\??\C:\work\Page.cs", "??")]
    [InlineData(@"\\", "")]
    [InlineData(@"C:\work\Page.cs", null)]
    [InlineData(@"\work\Page.cs", null)]
    [InlineData("/work/Page.cs", null)]
    [InlineData("Page.cs", null)]
    public void TheServerAPathAsks_IsKnownByItsSpelling(string path, string? expected) =>
        PathAccess.ServerOf(path).Should().Be(expected);

    /// <summary>A root on one server lets a reference be read from that server and from no other, on Windows, where such a
    /// path reaches a server at all.</summary>
    [Fact]
    public void ARootOnTheNetwork_ReachesItsOwnServerAlone()
    {
        var access = new PathAccess(new DesignEngineOptions { Roots = { @"\\eq-files\work" } });
        var elsewhere = !OperatingSystem.IsWindows();

        access.AllowsReference(@"\\EQ-FILES\packages\Library.dll").Should().BeTrue("a server's name has no case");
        access.AllowsReference(@"\\?\UNC\eq-files\packages\Library.dll").Should().BeTrue("the same server, written as a device");
        access.AllowsReference(@"C:\packages\Library.dll").Should().BeTrue();
        access.AllowsReference(@"\\eq-other\packages\Library.dll").Should().Be(elsewhere);
        access.AllowsReference(@"\\?\UNC\eq-other\packages\Library.dll").Should().Be(elsewhere);
    }
}
