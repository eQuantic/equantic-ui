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

    private static ServiceProvider Container(Action<IServiceCollection>? more = null)
    {
        var services = new ServiceCollection().AddDesignEngine();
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
        using var container = new ServiceCollection().AddDesignEngine().AddDesignEngine().BuildServiceProvider();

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
            .Should().Equal("\"Hello\"", "\"World\"");
        inspected.Properties.Single(property => property.Name == "role").Options
            .Should().Contain("TypeRole.Heading", "an enum's members still come first, before what a host registers");
    }
}
