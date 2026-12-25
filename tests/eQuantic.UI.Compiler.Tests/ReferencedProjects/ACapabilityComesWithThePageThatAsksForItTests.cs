using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// A page that asks a browser for something it can do (a camera, a clock) imports the class of the runtime that answers it,
/// from the module of the set that holds it, and a page that asks for nothing imports none (#2340). The boot registered every
/// one of them, so every page of every app downloaded the camera, the passkeys and the server's stream of events.
/// </summary>
public sealed class ACapabilityComesWithThePageThatAsksForItTests : IClassFixture<ACapabilityComesWithThePageThatAsksForItTests.BuiltOnce>
{
    private const string Manifest =
        """
        {
          "set": "0123456789abcdef",
          "core": ["$eq", "Text", "StatelessComponent", "VisualNode", "BuildContext"],
          "entries": { "WebCamera": "WebCamera", "WebClock": "WebClock", "WebTextClipboard": "WebTextClipboard", "WebAppStorage": "WebAppStorage" },
          "closure": ["runtime.js"],
          "devClosure": ["runtime.dev.js"],
          "imports": {},
          "capabilities": {
            "IAppStorage": { "class": "WebAppStorage", "file": "WebAppStorage.js" }, "ICamera": { "class": "WebCamera", "file": "WebCamera.js" },
            "IClock": { "class": "WebClock", "file": "WebClock.js" }, "ITextClipboard": { "class": "WebTextClipboard", "file": "WebTextClipboard.js" }
          }
        }
        """;

    /// <summary>A page that takes the camera, and asks its context for the clipboard.</summary>
    private const string Scanner =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/scan")]
        public sealed class Scanner(ICamera camera) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context)
            {
                var clipboard = context.GetService<ITextClipboard>();
                return new Text(camera.IsAvailable && clipboard is not null ? "ready" : "none", TypeRole.BodyM);
            }
        }
        """;

    private const string Plain =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/plain")]
        public sealed class Plain : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text("plain", TypeRole.BodyM);
        }
        """;

    /// <summary>A record, a plain class and a static class that ask, each a module written by a path of its own.</summary>
    private const string Askers =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        public sealed record Snippet(string Text)
        {
            public bool Copies(ComponentContext context) => context.GetService<ITextClipboard>() is not null;
        }

        public sealed class Stopwatch
        {
            public bool Runs(ComponentContext context) => context.GetService<IClock>() is not null;
        }

        public static class Scans
        {
            public static bool Can(ComponentContext context) => context.GetService<ICamera>() is not null;
        }
        """;

    private const string Tools =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/tools")]
        public sealed class Tools : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Text(new Snippet("a").Copies(context) && new Stopwatch().Runs(context) && Scans.Can(context) ? "all" : "some", TypeRole.BodyM);
        }
        """;

    /// <summary>A service of the app's own that the container builds with the SDK's clock.</summary>
    private const string Reminders =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        public interface IReminders
        {
            bool Late { get; }
        }

        public sealed class Reminders(IClock clock) : IReminders
        {
            public bool Late => clock is null;
        }
        """;

    private const string Agenda =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/agenda")]
        public sealed class Agenda(IReminders reminders) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(reminders.Late ? "late" : "on time", TypeRole.BodyM);
        }
        """;

    /// <summary>An interface of the app's own domain that carries the name of a capability.</summary>
    private const string Shifts =
        """
        namespace App.Shifts;

        public interface IClock
        {
            int Hour { get; }
        }

        public sealed class ShiftClock : IClock
        {
            public int Hour => 8;
        }
        """;

    private const string Shift =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/shift")]
        public sealed class Shift(App.Shifts.IClock clock) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(clock.Hour > 7 ? "open" : "closed", TypeRole.BodyM);
        }
        """;

    /// <summary>A storage only the server can run, and a page that takes a storage.</summary>
    private const string Storage =
        """
        using eQuantic.UI.Primitives;

        namespace App;

        [ServerOnly]
        public sealed class FileStorage : IAppStorage
        {
            public string? Get(string key) => File.Exists(key) ? File.ReadAllText(key) : null;
            public void Set(string key, string value) => File.WriteAllText(key, value);
            public void Remove(string key) => File.Delete(key);
        }
        """;

    private const string Notes =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/notes")]
        public sealed class Notes(IAppStorage storage) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(storage.Get("note") ?? "empty", TypeRole.BodyM);
        }
        """;

    /// <summary>A page that takes a capability no browser has.</summary>
    private const string Vault =
        """
        using eQuantic.UI.Primitives;

        namespace App.Screens;

        [Page("/vault")]
        public sealed class Vault(ISecretStore? secrets) : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text(secrets is null ? "none" : "a vault", TypeRole.BodyM);
        }
        """;

    private const string Program =
        """
        using Microsoft.Extensions.DependencyInjection;

        var services = new ServiceCollection();
        services.AddSingleton<App.IReminders, App.Reminders>();
        services.AddSingleton<App.Shifts.IClock, App.Shifts.ShiftClock>();
        services.AddScoped<eQuantic.UI.Primitives.IAppStorage, App.FileStorage>();
        """;

    private readonly Built _built;

    public ACapabilityComesWithThePageThatAsksForItTests(BuiltOnce once) => _built = once.Built;

    /// <summary>The app built once for the class, with the manifest a build is handed.</summary>
    public sealed class BuiltOnce : IDisposable
    {
        private readonly string _manifest = Path.Combine(Path.GetTempPath(), $"eq-capabilities-{Guid.NewGuid():N}.json");
        private readonly Solution _solution = new Solution().App("App", files:
        [
            ("Program.cs", Program),
            ("Askers.cs", Askers),
            ("Screens/Tools.cs", Tools),
            ("Reminders.cs", Reminders),
            ("Shifts.cs", Shifts),
            ("Screens/Scanner.cs", Scanner),
            ("Screens/Plain.cs", Plain),
            ("Screens/Agenda.cs", Agenda),
            ("Screens/Shift.cs", Shift),
            ("Storage.cs", Storage),
            ("Screens/Notes.cs", Notes),
            ("Screens/Vault.cs", Vault),
        ]);

        public BuiltOnce()
        {
            File.WriteAllText(_manifest, Manifest);
            Built = _solution.Build(runtimeModules: _manifest);
        }

        internal Built Built { get; }

        public void Dispose()
        {
            _solution.Dispose();
            File.Delete(_manifest);
        }
    }

    private string Module(string name) =>
        _built.Module(name) ?? throw new InvalidOperationException($"the build wrote no module {name}: {_built.Errors}");

    [Fact]
    public void ThePageThatTakesTheCamera_BuildsTheBrowsersAndImportsIt()
    {
        var module = Module("Scanner");

        module.Should().Contain("$eq.services.resolve($eq.services.provide('ICamera', () => new WebCamera(), 'singleton'))");
        module.Should().Contain("import { WebCamera } from \"@equantic/runtime/WebCamera.js\";");
    }

    [Fact]
    public void ACapabilityAskedOfTheContext_IsTheSame()
    {
        var module = Module("Scanner");

        module.Should().Contain("getService($eq.services.provide('ITextClipboard', () => new WebTextClipboard(), 'singleton'))");
        module.Should().Contain("import { WebTextClipboard } from \"@equantic/runtime/WebTextClipboard.js\";");
    }

    [Theory]
    [InlineData("Snippet", "ITextClipboard", "WebTextClipboard")]
    [InlineData("Stopwatch", "IClock", "WebClock")]
    [InlineData("Scans$can", "ICamera", "WebCamera")]
    public void ATypeThatIsNoComponent_BringsWhatItAsksFor(string name, string capability, string realization)
    {
        var module = Module(name);

        module.Should().Contain($"$eq.services.provide('{capability}', () => new {realization}(), 'singleton')");
        module.Should().Contain($"import {{ {realization} }} from \"@equantic/runtime/{realization}.js\";");
        Module("Tools").Should().NotContain(realization, "the module that asks is the one that imports it");
    }

    [Fact]
    public void APageThatAsksForNothing_ImportsNone() =>
        Module("Plain").Should().NotContain("Web").And.NotContain("services.provide");

    [Fact]
    public void AServiceOfTheAppsThatTakesOne_BringsItToThePageThatBuildsTheService()
    {
        var module = Module("Agenda");

        module.Should().Contain("new Reminders($eq.services.resolve($eq.services.provide('IClock', () => new WebClock(), 'singleton')))");
        module.Should().Contain("import { WebClock } from \"@equantic/runtime/WebClock.js\";");
    }

    /// <summary>The boot had registered the browser's clock under the name, and what is registered already wins, so the page was
    /// handed a clock with no <c>Hour</c>. The key is the full name, or the first of the two pages a person opened would decide
    /// which clock both got.</summary>
    [Fact]
    public void AnInterfaceOfTheAppsWithTheNameOfACapability_IsTheApps()
    {
        var module = Module("Shift");

        module.Should().Contain("$eq.services.provide('App.Shifts.IClock', () => new ShiftClock(), 'singleton')");
        module.Should().NotContain("WebClock");
    }

    /// <summary>What an app registers for a capability answers in the browser too (<see cref="AnAppsOwnCapabilityTests"/>), and a
    /// class marked <c>[ServerOnly]</c> is the server's answer alone.</summary>
    [Fact]
    public void AnAnswerTheAppRegistersForTheServer_StaysThere()
    {
        Module("Notes").Should().Contain("$eq.services.provide('IAppStorage', () => new WebAppStorage(), 'singleton')");
        _built.Module("FileStorage").Should().BeNull("the class writes a file, which no browser does");
        _built.Errors.Should().NotContain("error EQ", "nothing of the server's is read on the way to the browser, and the build stops only at the bundler it was not handed");
    }

    [Fact]
    public void ACapabilityNoBrowserHas_IsStillAnAbsence() =>
        Module("Vault").Should().Contain("$eq.services.resolve('ISecretStore')");
}
