using eQuantic.UI.Design.Operations;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// The engine as a host composes it (#2587): one door, <see cref="DesignEngine.Handle"/>, behind which every method is
/// an <see cref="IDesignOperation"/> found by its name, and the seams a host plugs into without touching the engine.
/// </summary>
public sealed class TheEngineAnswersThroughItsOperationsTests : IDisposable
{
    private readonly ProbeProject _probe = new();

    public void Dispose() => _probe.Dispose();

    private ServiceProvider Container(Action<IServiceCollection>? more = null)
    {
        var services = new ServiceCollection().AddDesignEngine(options => options.Roots.Add(_probe.Directory));
        more?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private DesignEngine Initialized(ServiceProvider container)
    {
        var engine = container.GetRequiredService<DesignEngine>();
        var initialized = engine.Handle(_probe.Initialize(1));
        initialized.Error.Should().BeNull();
        return engine;
    }

    [Fact]
    public void ARequestReachesItsOperation_AndItsResponseCarriesItsId()
    {
        using var container = Container();
        var engine = Initialized(container);

        var response = engine.Handle(_probe.About(7, "compile"));

        response.Id.Should().Be(7);
        response.Error.Should().BeNull();
        response.Result.Should().BeOfType<CompileResult>().Which.ClassName.Should().Be("Probe");
    }

    [Fact]
    public void AnUnknownMethod_IsAnsweredWithAnErrorNamingIt()
    {
        using var container = Container();

        var response = container.GetRequiredService<DesignEngine>().Handle(new DesignRequest(3, "levitate", null));

        response.Id.Should().Be(3);
        response.Result.Should().BeNull();
        response.Error.Should().Contain("levitate");
    }

    [Fact]
    public void AnOperationAHostRegisters_IsReachedByItsMethod()
    {
        using var container = Container(services => services.AddSingleton<IDesignOperation, CountOperation>());
        var engine = Initialized(container);

        var response = engine.Handle(new DesignRequest(2, "count", null));

        response.Error.Should().BeNull();
        response.Result.Should().BeOfType<int>().Which.Should().BeGreaterThan(0);
    }

    [Fact]
    public void TwoOperationsForOneMethod_StopTheEngine_NamingTheMethodAndBothTypes()
    {
        using var container = Container(services => services.AddSingleton<IDesignOperation, ShadowCompileOperation>());

        var resolve = () => container.GetRequiredService<DesignEngine>();

        resolve.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("'compile'")
            .And.Contain(typeof(CompileOperation).FullName)
            .And.Contain(typeof(ShadowCompileOperation).FullName);
    }

    [Fact]
    public void AddingTheEngineTwice_RegistersNoOperationTwice()
    {
        using var container = new ServiceCollection()
            .AddDesignEngine(options => options.AllowAnyPath = true).AddDesignEngine().BuildServiceProvider();

        container.GetServices<IDesignOperation>().Should().OnlyHaveUniqueItems(operation => operation.Method);
        container.GetRequiredService<DesignEngine>().Should().NotBeNull();
    }

    [Fact]
    public void TwoEngines_KeepTheirOwnSessions()
    {
        using var container = Container();
        var initialized = Initialized(container);
        var fresh = container.GetRequiredService<DesignEngine>();

        initialized.Handle(_probe.About(2, "compile")).Error.Should().BeNull();
        fresh.Handle(_probe.About(2, "compile")).Error.Should().Contain("initialize first",
            "a second engine resolved from the same container has a session of its own");
    }

    [Fact]
    public void APaletteSourceAHostRegisters_FollowsTheFrameworksEntries_AndTakesNoNameOver()
    {
        using var container = Container(services => services.AddSingleton<IPaletteSource, SignaturePaletteSource>());
        var engine = Initialized(container);

        var palette = engine.Handle(new DesignRequest(2, "palette", null)).Result.Should().BeOfType<PaletteEntry[]>().Subject;

        var signature = Array.FindIndex(palette, entry => entry.Name == "Signature");
        signature.Should().BeGreaterThanOrEqualTo(0);
        palette[signature].Source.Should().Be("host");
        palette.Take(signature).Should().Contain(entry => entry.Source == "framework");
        palette.Skip(signature).Should().OnlyContain(entry => entry.Source == "host",
            "a host's entries come after the app's and the framework's");
        palette.Single(entry => entry.Name == "Text").Source.Should().Be("framework",
            "the first entry of a name is kept, and the framework's comes first");
    }

    [Fact]
    public void PropertyOptionsAHostRegisters_AnswerATypeTheEngineOffersNothingFor()
    {
        using var container = Container(services => services.AddSingleton<IPropertyOptions, GreetingOptions>());
        var engine = Initialized(container);
        var origin = _probe.OriginOf("new Text(\"Photon\", TypeRole.Heading, context.Theme.TextPrimary)");

        var inspected = engine.Handle(_probe.About(2, "inspect", origin)).Result.Should().BeOfType<InspectResult>().Subject;

        inspected.Properties.Single(property => property.Name == "content").Options
            .Should().Equal(["\"Hello\"", "\"World\"", "title"],
                "the host's source answers by type, and by what is in scope where the construction is written");
        inspected.Properties.Single(property => property.Name == "role").Options
            .Should().Contain("TypeRole.Heading", "an enum's members still come first, before what a host registers");
    }

    [Fact]
    public void AnEngineGivenNoRoots_IsNotBuilt()
    {
        using var container = new ServiceCollection().AddDesignEngine().BuildServiceProvider();

        var resolve = () => container.GetRequiredService<DesignEngine>();

        resolve.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Roots").And.Contain("AllowAnyPath");
    }

    /// <summary>A page may never return, so a frame always has a time: none, a time gone by, .NET's own infinite one and
    /// one past what a wait can hold are refused where the host set them and not at the first frame.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue + 1L)]
    public void AnEngineGivenNoTimeForAFrame_IsNotBuilt(long milliseconds)
    {
        using var container = new ServiceCollection().AddDesignEngine(options =>
        {
            options.AllowAnyPath = true;
            options.FrameDeadline = TimeSpan.FromMilliseconds(milliseconds);
        }).BuildServiceProvider();

        var resolve = () => container.GetRequiredService<DesignEngine>();

        resolve.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain("FrameDeadline");
    }

    [Fact]
    public void AFrameHasTenSeconds_UnlessTheHostSaysOtherwise() =>
        new DesignEngineOptions().FrameDeadline.Should().Be(TimeSpan.FromSeconds(10));

    [Theory]
    [InlineData("projectDir")]
    [InlineData("refsFile")]
    [InlineData("path")]
    [InlineData("origin")]
    [InlineData("buffers")]
    public void APathOutsideTheRoots_IsRefused_BeforeAnythingIsRead(string parameter)
    {
        using var container = Container();
        var engine = Initialized(container);
        var outside = Path.Combine(Path.GetTempPath(), "eq-elsewhere-" + Guid.NewGuid().ToString("N"), "Secret.cs");
        var within = _probe.Page;
        var parameters = parameter switch
        {
            "projectDir" => new DesignParams { ProjectDir = Path.GetDirectoryName(outside) },
            "refsFile" => new DesignParams { ProjectDir = _probe.Directory, RefsFile = outside },
            "path" => new DesignParams { Path = outside, Text = ProbeProject.Source },
            "origin" => new DesignParams { Path = within, Text = ProbeProject.Source, Origin = $"{outside}|0:0|0:1" },
            _ => new DesignParams { Path = within, Text = ProbeProject.Source, Buffers = [new OpenBuffer(outside, "")] },
        };

        var method = parameter switch
        {
            "projectDir" or "refsFile" => "initialize",
            "origin" => "inspect",
            _ => "compile",
        };
        var response = engine.Handle(new DesignRequest(5, method, parameters));

        response.Id.Should().Be(5);
        response.Error.Should().Contain($"'{parameter}'").And.Contain("outside the directories");
    }

    [Fact]
    public void APathThatClimbsOutOfARoot_IsRefused()
    {
        using var container = Container();
        var engine = Initialized(container);
        var climbing = Path.Combine(_probe.Directory, "..", Path.GetFileName(_probe.Directory) + "-sibling", "Probe.cs");

        engine.Handle(new DesignRequest(6, "compile", new DesignParams { Path = climbing, Text = ProbeProject.Source }))
            .Error.Should().Contain("outside the directories");
    }

    [Fact]
    public void AnEngineAllowedAnyPath_AnswersForAProjectAnywhere()
    {
        using var container = new ServiceCollection()
            .AddDesignEngine(options => options.AllowAnyPath = true).BuildServiceProvider();
        var engine = container.GetRequiredService<DesignEngine>();

        engine.Handle(_probe.Initialize(1)).Error.Should().BeNull();
        engine.Handle(_probe.About(2, "compile")).Error.Should().BeNull();
    }

    [Fact]
    public void AnOperationAHostRegisters_ReadsArgumentsTheProtocolDoesNotDeclare()
    {
        using var container = Container(services => services.AddSingleton<IDesignOperation, ExtractOperation>());
        var engine = Initialized(container);
        var request = System.Text.Json.JsonSerializer.Deserialize<DesignRequest>(
            """{"id":4,"method":"extract","params":{"origin":null,"componentName":"ProfileCard","keepState":true}}""")!;

        var response = engine.Handle(request);

        response.Error.Should().BeNull();
        response.Result.Should().Be("ProfileCard:True");
        request.Params!.Arguments.Should().ContainKeys("componentName", "keepState")
            .And.NotContainKey("origin", "a field the protocol declares is never an argument");
    }

    [Fact]
    public void ASessionBuiltWithoutAHost_AppliesTheSameRoots()
    {
        var session = Sessions.Within(_probe.Directory);
        var outside = Path.Combine(Path.GetTempPath(), "eq-elsewhere-" + Guid.NewGuid().ToString("N"));

        var initialize = () => session.Initialize(outside, refsFile: null, generatedDir: null);

        initialize.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain("'projectDir'");
        session.Initialize(_probe.Directory, _probe.RefsFile, generatedDir: null).AssemblyName.Should().Be("Probe");
    }

    [Fact]
    public void AnOperationAHostRegisters_ReadsTheBufferAndItsScope()
    {
        using var container = Container(services => services.AddSingleton<IDesignOperation, LocalsOperation>());
        var engine = Initialized(container);
        var origin = _probe.OriginOf("new Text(\"Photon\", TypeRole.Heading, context.Theme.TextPrimary)");

        engine.Handle(_probe.About(2, "locals", origin)).Result.Should().BeOfType<string[]>()
            .Which.Should().Contain(["title", "page"]);

        var anotherFile = Path.Combine(_probe.Directory, "Screens", "Other.cs") + "|0:0|0:1";
        engine.Handle(_probe.About(3, "locals", anotherFile)).Result.Should().Be("no construction there",
            "an origin that names another file names nothing in this one");
    }

    [Fact]
    public void ARequestWithNoMethod_IsAnsweredAsAnUnknownOne()
    {
        using var container = Container();
        var request = System.Text.Json.JsonSerializer.Deserialize<DesignRequest>("""{"id":8}""")!;

        var response = container.GetRequiredService<DesignEngine>().Handle(request);

        response.Id.Should().Be(8);
        response.Error.Should().Contain("unknown method");
    }
}
