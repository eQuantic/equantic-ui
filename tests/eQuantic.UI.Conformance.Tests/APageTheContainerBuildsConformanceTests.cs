using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A page as the container builds it, on both sides (#2070): .NET builds it with <c>ActivatorUtilities</c>, as the
/// server does, and the browser with what eqc wrote from the same <c>Program.cs</c>. The app is built as the SDK builds
/// one, with <c>MapPage&lt;T&gt;</c> bound to the server's. A page <c>MapPage&lt;T&gt;</c> routes carries no attribute, so
/// the interfaces it takes that are values were left to whoever draws it, and the router draws it with nothing; and a
/// page another component draws lost what that component passed.
/// </summary>
public class APageTheContainerBuildsConformanceTests
{
    private const string Pages =
        """
        using eQuantic.UI.Code;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Web;

        namespace App;

        [NotAService]
        public interface IMark { string Of(string text); }
        public interface INamer { string Name { get; } }
        public sealed class Namer : INamer { public string Name => "namer"; }
        public sealed class Stars(INamer namer) : IMark { public string Of(string text) => "*" + text + namer.Name; }
        public sealed class Dots : IMark { public string Of(string text) => "." + text; }
        public sealed class Dashes : ITextInputFormatter
        {
            public TextEditingValue Format(TextEditingValue current, TextEdit edit) => current;
            public TextEditingValue? Command(TextEditingValue current, TextCommand command) => null;
            public bool Prose => false;
            public bool Overwriting => true;
            public bool IsLiteral(string text, int index) => text[index] == '-';
        }

        public sealed class RouteAttribute(string route) : PageAttribute(route);

        [Page("/declared")]
        public sealed class Declared(IMark mark, string text = "a") : StatelessComponent
        {
            public string Says() => mark.Of(text);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        [Route("/extended")]
        public sealed class Extended(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("e");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Routed(string text = "b", INamer? namer = null, IMark? mark = null) : StatelessComponent
        {
            public string Says() => (mark is null ? "none" : mark.Of(text)) + "|" + (namer is null ? "nobody" : namer.Name);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Ruled(ITextInputFormatter rule) : StatelessComponent
        {
            public string Says() => rule.Overwriting + "|" + rule.IsLiteral("a-b", 1);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Dom(IMark mark, INamer namer) : HtmlElement
        {
            public string Says() => mark.Of("d") + namer.Name;
            public override HtmlNode Render() => new HtmlNode { Tag = "p" };
        }

        [Page("/paged")]
        public sealed class Paged(IMark? mark = null, string text = "p") : StatelessComponent
        {
            public string Says() => (mark is null ? "none" : mark.Of("")) + text;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        [Page("/spoken")]
        public sealed class Spoken(ICodeLanguage? language = null) : StatelessComponent
        {
            public string Says() => language is null ? "none" : language.Name;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        [Page("/based")]
        public abstract class Based(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("base");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Derived(IMark mark) : Based(mark);

        public sealed class Helped(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("h");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Asked(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("q");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        // Each of these is routed through code of the app's: a type's parameter, a base list, an interface, an override, the
        // name of a method nothing calls, an extension block.
        public sealed class OfAType(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("t");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfABaseList(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("l");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAnInterface(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("i");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAnExplicitOne(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("x");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAnOverride(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("o");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAMethodsName(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("n");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfMapPagesName(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("m");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAnExtension(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("e");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class OfAnExtendedGroup(IMark mark) : StatelessComponent
        {
            public string Says() => mark.Of("g");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        // Pages written as DOM, whose prefetch alone uses what they take, and whose constructor is the browser's to run too.
        [Page("/guarded")]
        public sealed class Guarded : HtmlElement, IServerPrefetch
        {
            private readonly INamer _namer;
            private string _name = "";
            public Guarded(INamer namer) { _namer = namer ?? throw new System.ArgumentNullException(nameof(namer)); }

            [ServerOnly]
            public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken token)
            {
                _name = _namer.Name;
                return System.Threading.Tasks.Task.CompletedTask;
            }

            public string Says() => "guarded";
            public override HtmlNode Render() { return new HtmlNode { Tag = "p" }; }
        }

        [Page("/measured")]
        public sealed class Measured : HtmlElement, IServerPrefetch
        {
            private int _length;
            private string _name = "";
            private INamer Kept { get; set { field = value; _length = value.Name.Length; } }
            public Measured(INamer namer) { Kept = namer; }

            [ServerOnly]
            public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken token)
            {
                _name = Kept.Name;
                return System.Threading.Tasks.Task.CompletedTask;
            }

            public string Says() => _length.ToString();
            public override HtmlNode Render() { return new HtmlNode { Tag = "p" }; }
        }

        [Page("/configured")]
        public sealed class Configured(Microsoft.Extensions.Configuration.IConfiguration configuration) : HtmlElement, IServerPrefetch
        {
            private string _title = "";

            [ServerOnly]
            public System.Threading.Tasks.Task PrefetchAsync(System.IServiceProvider services, System.Threading.CancellationToken token)
            {
                _title = Load();
                return System.Threading.Tasks.Task.CompletedTask;
            }

            private string Load() => configuration["Title"] ?? "none";
            public string Says() => "configured";
            public override HtmlNode Render() { return new HtmlNode { Tag = "p" }; }
        }

        [Page("/themed")]
        public sealed class Themed(IAppTheme theme) : StatelessComponent
        {
            public string Says() => (theme is PhotonTheme) + "|" + theme.DisabledOpacity + "|" + theme.Shape(ShapeScale.Medium)
                + "|" + theme.Elevation(2)[0].Blur + "|" + (theme == PhotonTheme.Instance) + "|" + (PhotonTheme.Instance is PhotonTheme);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        [Page("/frame")]
        public sealed class Frame : StatelessComponent
        {
            public string Says() => new Paged().Says() + ", " + new Paged(new Dots(), "u").Says() + ", " + new Paged(text: "v").Says()
                + ", " + new Declared(new Dots()).Says() + ", " + new Extended(new Dots()).Says();
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        """;

    private const string Program =
        """
        using eQuantic.UI.Code;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Server;
        using Microsoft.AspNetCore.Routing;
        using Microsoft.Extensions.Configuration;
        using Microsoft.Extensions.DependencyInjection;

        App.Setup.Register(new ServiceCollection());

        namespace App
        {
            public static class Setup
            {
                public static void Register(IServiceCollection services)
                {
                    services.AddSingleton<IMark, Stars>();
                    services.AddSingleton<INamer, Namer>();
                    services.AddSingleton<ITextInputFormatter, Dashes>();
                    services.AddSingleton<ICodeLanguage, JsonLanguage>();
                    services.AddSingleton<IAppTheme, PhotonTheme>();
                    services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
                }

                public static void Map(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app)
                {
                    app.MapPage<Routed>("/routed");
                    app.MapPage<Ruled>("/ruled");
                    app.MapPage<Dom>("/dom");
                    app?.MapPage<Asked>("/asked");
                    Section<Helped>(app!, "helped");
                    new Area<OfAType>().Map(app!);
                    new Lists().Map(app!);
                    IPageRouter router = new PageRouter();
                    router.Route<OfAnInterface>(app!, "/interface");
                    ((IOtherRouter)new PageRouter()).Send<OfAnExplicitOne>(app!);
                    RouterKind kind = new DirectKind();
                    kind.Put<OfAnOverride>(app!);
                    System.Action<IEndpointRouteBuilder, string> put = Under<string, OfAMethodsName>;
                    put(app!, "/name");
                    System.Func<string, string?, IEndpointRouteBuilder> map = app!.MapPage<OfMapPagesName>;
                    map("/map", null);
                    app!.Place<OfAnExtension>("/extension");
                    new Group<OfAnExtendedGroup>(app!).Open("/group");
                }

                private static void Section<TPage>(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app, string name)
                    where TPage : StatelessComponent => Under<string, TPage>(app, "/section/" + name);

                private static void Under<TGroup, TPage>(Microsoft.AspNetCore.Routing.IEndpointRouteBuilder app, string route)
                    where TPage : StatelessComponent => app.MapPage<TPage>(route);
            }

            public sealed class Area<TPage> where TPage : class
            {
                public void Map(IEndpointRouteBuilder app) => app.MapPage<TPage>("/area");
            }

            public abstract class AreaBase<TPage> where TPage : class
            {
                public void Map(IEndpointRouteBuilder app) => app.MapPage<TPage>("/list");
            }

            public sealed class Lists : AreaBase<OfABaseList>;

            public interface IPageRouter { void Route<TPage>(IEndpointRouteBuilder app, string route) where TPage : class; }
            public interface IOtherRouter { void Send<TPage>(IEndpointRouteBuilder app) where TPage : class; }

            // The class that writes the method is not the one that says which interface it answers.
            public abstract class RouterBase
            {
                public void Route<TPage>(IEndpointRouteBuilder app, string route) where TPage : class => app.MapPage<TPage>(route);
            }

            public sealed class PageRouter : RouterBase, IPageRouter, IOtherRouter
            {
                void IOtherRouter.Send<TPage>(IEndpointRouteBuilder app) => app.MapPage<TPage>("/other");
            }

            public abstract class RouterKind { public abstract void Put<TPage>(IEndpointRouteBuilder app) where TPage : class; }
            public sealed class DirectKind : RouterKind
            {
                public override void Put<TPage>(IEndpointRouteBuilder app) => app.MapPage<TPage>("/kind");
            }

            public sealed record Group<TPage>(IEndpointRouteBuilder App) where TPage : class;

            public static class RouteBlocks
            {
                extension(IEndpointRouteBuilder app)
                {
                    public void Place<TPage>(string route) where TPage : class => app.MapPage<TPage>(route);
                }

                extension<TPage>(Group<TPage> group) where TPage : class
                {
                    public void Open(string route) => group.App.MapPage<TPage>(route);
                }
            }
        }
        """;

    private static readonly string[] Names = ["Declared", "Extended", "Routed", "Ruled", "Dom", "Paged", "Spoken", "Derived", "Helped", "Asked", "Frame",
        "OfAType", "OfABaseList", "OfAnInterface", "OfAnExplicitOne", "OfAnOverride", "OfAMethodsName", "OfMapPagesName", "OfAnExtension",
        "OfAnExtendedGroup", "Guarded", "Measured", "Configured", "Themed"];

    [SkippableFact]
    public void APage_IsBuiltInTheBrowserAsTheServersContainerBuildsIt()
    {
        var bun = JsExecutor.RequireBun();
        using var solution = new Solution().App("App", files: [("Program.cs", Program), ("Pages/Pages.cs", Pages)]);
        var built = solution.Build(bun: bun);
        built.Failed.Should().BeFalse($"the app builds and bundles:\n{built.Errors}");

        InTheBrowser(bun, solution, built).Should().Equal(OnTheServer(solution.AssemblyOf("App")));
    }

    /// <summary>
    /// A class of the SDK an app registers for a value is written <c>new PhotonTheme()</c> in the browser, so its twin is a
    /// class too. The default theme's was an object with an <c>instance</c>: the app built, and its page threw as it opened.
    /// </summary>
    [SkippableFact]
    public void EveryClassOfTheSdkAnAppMayRegisterForAValue_IsAClassInTheBrowser()
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        var exports = ConformanceRunner.RuntimeExports.Value.ToHashSet(StringComparer.Ordinal);
        var registrable = new[] { typeof(IAppTheme), typeof(ICodeLanguage), typeof(SheetController), typeof(StatelessComponent) }
            .Select(type => type.Assembly).Distinct().SelectMany(assembly => assembly.GetExportedTypes())
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && type.GetConstructors().Length > 0
                && type.GetInterfaces().Any(contract => contract.IsDefined(typeof(NotAServiceAttribute), false)) && exports.Contains(type.Name))
            .Select(type => type.Name).ToList();
        registrable.Should().Contain(["PhotonTheme", "JsonLanguage"]);

        ConformanceRunner.RuntimeExportKinds(registrable).Where(kind => kind.Value != "function").Select(kind => kind.Key).Should().BeEmpty();
    }

    /// <summary>What each page says, built by .NET's container over the registrations the app wrote.</summary>
    private static string[] OnTheServer(string assembly)
    {
        var loaded = new System.Runtime.Loader.AssemblyLoadContext("ContainerPages", isCollectible: true);
        try
        {
            using var image = new MemoryStream(File.ReadAllBytes(assembly));
            var app = loaded.LoadFromStream(image);
            var services = new ServiceCollection();
            app.GetType("App.Setup")!.GetMethod("Register")!.Invoke(null, [services]);
            using var provider = services.BuildServiceProvider();
            return Names.Select(name =>
            {
                var type = app.GetType($"App.{name}")!;
                return (string)type.GetMethod("Says")!.Invoke(ActivatorUtilities.CreateInstance(provider, type), null)!;
            }).ToArray();
        }
        finally
        {
            loaded.Unload();
        }
    }

    /// <summary>What each page's twin says, built as the browser's router builds it (<c>buildPage</c>), from the modules
    /// the build wrote.</summary>
    private static string[] InTheBrowser(string bun, Solution solution, Built built)
    {
        // The runtime a module imports by its bare name, resolved the way a page's import map does.
        var shim = Path.Combine(solution.Root, "node_modules", "@equantic", "runtime");
        Directory.CreateDirectory(shim);
        File.WriteAllText(Path.Combine(shim, "package.json"), """{ "name": "@equantic/runtime", "type": "module", "main": "index.js" }""");
        File.WriteAllText(Path.Combine(shim, "index.js"), $"export * from '{ConformanceRunner.RuntimeJsUrl()}';\n");

        var modules = new Uri(Path.GetDirectoryName(built.ModulePath("Declared"))! + Path.DirectorySeparatorChar).AbsoluteUri;
        var router = new Uri(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Runtime", "src", "core", "service-provider.ts")).AbsoluteUri;
        var driver = Path.Combine(solution.Root, "build-pages.mjs");
        File.WriteAllText(driver,
            $"import {{ buildPage }} from '{router}';\n"
            + string.Concat(Names.Select(page => $"import {{ {page} }} from '{modules}{page}.ts';\n"))
            + $"console.log(JSON.stringify([{string.Join(", ", Names)}].map((page) => buildPage(page).says())));\n");
        var (code, stdout, stderr) = JsExecutor.RunProcess(bun, ["run", driver], 30000);
        code.Should().Be(0, $"every page builds in the browser's engine:\n{stderr}\n{stdout}\n{built.Module("Routed")}");
        return JsonSerializer.Deserialize<string[]>(stdout.Trim())!;
    }
}
