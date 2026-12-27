using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A <c>[ServerAction]</c> the server registers no action for is refused where the mark is written (EQ2025, #2817). C#
/// takes the mark on any method. On another type's the body was written into the browser's module and ran there, and on a
/// component's private or static one the page called an action the server does not have. What the server does register is
/// <c>ServerActionMarkConformanceTests</c>' question, asked of its own registry.
/// </summary>
public sealed class AServerActionNobodyRegistersTests
{
    private const string Head = "using System; using System.Threading.Tasks; using eQuantic.UI.Primitives; using eQuantic.UI.Components; "
        + "using static eQuantic.UI.Components.UI; using Rpc = eQuantic.UI.Primitives.ServerActionAttribute;";

    private const string Build = "public override VisualNode Build(ComponentContext context) => Text(\"kept\", TypeRole.BodyM);";

    /// <summary>What marks <c>Of</c>, what the page does with it, who the refusal names and what it says to write.</summary>
    public static TheoryData<string, string, string, string, string> Marks => new()
    {
        { "a class", "public class Store { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class, through an alias", "public class Store { [Rpc] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class that uses the server", "public class Store { [ServerAction] public string Of() => System.IO.File.ReadAllText(\"kept\"); }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a record", "public record Store { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a struct", "public struct Store { public Store() { } [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a generic class", "public class Box<T> { [ServerAction] public string Of() => \"kept\"; }", "new Box<int>().Of()", "'Box<T>.Of()'", "a public method of a component" },
        { "an exception", "public class Store : Exception { [ServerAction] public string Of() => \"kept\"; }", "new Store().Of()", "'Store.Of()'", "a public method of a component" },
        { "a class of static methods", "public static class Shelves { [ServerAction] public static string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "a class with state of its own", "public static class Shelves { public static int At = 1; [ServerAction] public static string Of() => \"kept\"; }", "Shelves.Of()", "'Shelves.Of()'", "a public method of a component" },
        { "an extension", "public static class Shelves { [ServerAction] public static string Of(this int n) => \"kept\"; }", "1.Of()", "'Shelves.Of(int)'", "a public method of a component" },
        { "an extension block", "public static class Shelves { extension(int n) { [ServerAction] public string Of() => \"kept\"; } }", "1.Of()", ".Of()'", "a public method of a component" },
        { "a class in a component", $"public class Panel : StatelessComponent {{ public class In {{ [ServerAction] public string Of() => \"kept\"; }} {Build} }}", "new Panel.In().Of()", "'Panel.In.Of()'", "a public method of a component" },
        { "an element", "public class Panel : eQuantic.UI.Web.HtmlElement { [ServerAction] public string Of() => \"kept\"; public override eQuantic.UI.Web.HtmlNode Render() => new() { Tag = \"p\" }; }", "new Panel().Of()", "'Panel.Of()'", "a public method of a component" },

        { "an interface's default a class takes", "public interface IStore { [ServerAction] string Of() => \"kept\"; } public class Store : IStore { }", "new Store() is IStore s ? s.Of() : \"\"", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface's method a class implements", "public interface IStore { [ServerAction] string Of(); } public class Store : IStore { public string Of() => \"n\"; }", "new Store().Of()", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface's method a component implements", $"public interface IStore {{ [ServerAction] string Of(); }} public class Panel : StatelessComponent, IStore {{ public string Of() => \"n\"; {Build} }}", "new Panel().Of()", "'IStore.Of()'", "Mark the method of the component" },
        { "an interface behind another", "public interface IBase { [ServerAction] string Of() => \"kept\"; } public interface IStore : IBase { } public class Store : IStore { }", "new Store() is IStore s ? s.Of() : \"\"", "'IBase.Of()'", "Mark the method of the component" },
        { "an interface's static method", "public interface IStore { [ServerAction] static string Of() => \"kept\"; }", "IStore.Of()", "'IStore.Of()'", "Mark the method of the component" },
        { "one interface two classes take", "public interface IStore { [ServerAction] string Of() => \"kept\"; } public class Store : IStore { } public class Other : IStore { }", "new Store().ToString() + new Other()", "'IStore.Of()'", "Mark the method of the component" },

        { "a private method", Panel("[ServerAction] private string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a protected method", Panel("[ServerAction] protected string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "an internal method", Panel("[ServerAction] internal string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a protected internal method", Panel("[ServerAction] protected internal string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a method with no modifier", Panel("[ServerAction] string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it public" },
        { "a static method", Panel("[ServerAction] public static string Of() => \"kept\";"), "new Panel()", "'Panel.Of()'", "Make it an instance method" },
        { "an explicit implementation", "public interface IStore { string Of(); } " + Panel("[ServerAction] string IStore.Of() => \"kept\";").Replace("StatelessComponent", "StatelessComponent, IStore"), "new Panel()", "'Panel.", "Declare it as a public method" },
        { "an operator", Panel("[ServerAction] public static string operator +(Panel p, int n) => \"kept\";"), "new Panel() + 1", "'Panel.operator +(Panel, int)'", "Move the code into one" },
        { "a conversion", Panel("[ServerAction] public static implicit operator string(Panel p) => \"kept\";"), "new Panel()", "'Panel.implicit operator string(Panel)'", "Move the code into one" },
        { "a finalizer", Panel("[ServerAction] ~Panel() => _ = \"kept\";"), "new Panel()", "'Panel.~Panel()'", "Move the code into one" },
        { "a local function", Panel("public string Go() { [ServerAction] string Of() => \"kept\"; return Of(); }"), "new Panel()", "The local function 'Of' of 'Panel.Go()'", "Move the code into one" },
        { "a local function of an action", Panel("[ServerAction] public string Go() { [ServerAction] string Of() => \"kept\"; return Of(); }"), "new Panel()", "The local function 'Of' of 'Panel.Go()'", "Move the code into one" },
        { "a local function of a getter", Panel("public string Go { get { [ServerAction] string Of() => \"kept\"; return Of(); } }"), "new Panel()", "The local function 'Of' of 'Panel.Go'", "Move the code into one" },
        { "a lambda", Panel("public string Go() { var of = [ServerAction] () => \"kept\"; return of(); }"), "new Panel()", "A lambda of 'Panel.Go()'", "Move the code into one" },
        { "a lambda a field starts from", Panel("private readonly Func<string> _of = [ServerAction] () => \"kept\"; public string Go() => _of();"), "new Panel()", "A lambda of 'Panel._of'", "Move the code into one" },
        { "a local function of an abstract component", $"public abstract class Base : StatelessComponent {{ public string Go() {{ [ServerAction] string Of() => \"kept\"; return Of(); }} }} public class Panel : Base {{ {Build} }}", "new Panel()", "The local function 'Of' of 'Base.Go()'", "Move the code into one" },
    };

    private static string Home(string members) => $"public sealed class Home : StatelessComponent {{ {members} {Build} }}";

    private static string Panel(string members) => $"public class Panel : StatelessComponent {{ {members} {Build} }}";

    [Theory]
    [MemberData(nameof(Marks))]
    public void AnActionTheServerDoesNotRegister_FailsTheBuild_AtItsMark(string name, string source, string use, string named, string instead)
    {
        foreach (var shared in new[] { false, true })
        {
            using var solution = new Solution();
            (string, string) model = ("Model/Store.cs", $"{Head}\nnamespace Shop.Model;\n{source}");
            (string, string) home = ("Screens/Home.cs", $"{Head} using Shop.Model;\nnamespace App.Screens;\n{Home($"public object Go() => {use};")}");
            if (shared) solution.Library("Shop", files: model).App("App", references: ["Shop"], files: home);
            else solution.App("App", files: [model, home]);

            var built = solution.Build();

            var told = built.Errors.Split('\n').Where(line => line.Contains("error EQ")).ToList();
            var refused = told.Should().ContainSingle(line => line.Contains("EQ2025"), $"{name}: one mark is told once:\n{built.Errors}").Which;
            refused.Should().Contain("Store.cs(3,").And.Contain(named).And.Contain("[ServerAction]").And.Contain(instead);
            var column = int.Parse(refused.Split("Store.cs(3,")[1].Split(')')[0]);
            source[(column - 1)..].Should().Match(at => at.StartsWith("ServerAction]") || at.StartsWith("Rpc]"), $"{name}: at the mark");
        }
    }

    /// <summary>The mark stands in the interface's file, and that is the file to open.</summary>
    [Fact]
    public void AMarkInAnotherFile_IsToldThere()
    {
        using var solution = new Solution().App("App", files: [
            ("Model/IStore.cs", $"{Head}\nnamespace App.Screens;\n\npublic interface IStore {{ [ServerAction] string Of() => \"kept\"; }}"),
            ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\npublic class Store : IStore {{ }}\n{Home("public object Go() => new Store();")}")]);

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("IStore.cs(4,").And.Contain("EQ2025");
    }

    /// <summary>An abstract component's action is told as that, whatever else keeps the server from registering it.</summary>
    [Theory]
    [InlineData("public virtual")]
    [InlineData("public static")]
    [InlineData("private")]
    public void AnActionOfAnAbstractComponent_IsToldAsOne(string modifiers)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic abstract class Base : StatelessComponent {{ [ServerAction] {modifiers} string Of() => \"kept\"; }}\npublic class Panel : Base {{ {Build} }}\n{Home("")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle().Which.Should().Contain("EQ2012");
    }

    /// <summary>Where nothing binds a type's base, the build writes a component by the <c>Build</c> it declares, with a stub, and
    /// any other as a class, whose bodies cross.</summary>
    [Theory]
    [InlineData(Build, false)]
    [InlineData("", true)]
    public void ATypeOverABaseNothingBinds_IsToldWhereItsBodyWouldCross(string build, bool refused)
    {
        var panel = new ComponentCompiler().CompileSource(
            $"{Head}\npublic class Panel : Missing {{ [ServerAction] public string Of() => \"the body\"; {build} }}\n{Home("public string Go() => new Panel().Of();")}", "Home.cs")
            .Single(result => result.ComponentName == "Panel");

        panel.Errors.Select(error => error.Code).Should().Equal(refused ? ["EQ2025"] : Array.Empty<string>());
        if (!refused) panel.TypeScript.Should().Contain("/Of', [])").And.NotContain("the body");
    }

    /// <summary>The mark is inherited, so the server runs an override of a marked method as the action of its own type,
    /// under the name and the wait the base gives. Its body was written into the browser's module (#2817).</summary>
    [Theory]
    [InlineData("[ServerAction] public virtual", "Of", "")]
    [InlineData("[Rpc] public virtual", "Of", "")]
    [InlineData("[ServerAction(Name = \"Kept\", TimeoutSeconds = 2 * 60)] public virtual", "Kept", ", { timeoutMs: 120000 }")]
    [InlineData("private const string Stored = \"Kept\"; [ServerAction(Name = Stored)] public virtual", "Kept", "")]
    public void AnOverrideOfAServerAction_IsOne_UnderItsOwnType(string mark, string id, string wait)
    {
        var shelf = $"{Head}\nnamespace Shop.Model;\npublic class Shelf : StatefulComponent {{ {mark} Task<string> Of(int n) => Task.FromResult(\"the shelf's body\"); {Build} }}";
        const string store = "public class Middle : Shelf { public override Task<string> Of(int n) => Task.FromResult(\"the middle's body\"); } "
            + "public class Store : Middle { public override Task<string> Of(int n) => Task.FromResult(System.IO.File.ReadAllText(\"the store's body\")); }";
        foreach (var shared in new[] { false, true })
        {
            using var solution = new Solution();
            (string, string) home = ("Screens/Home.cs", $"{Head} using Shop.Model;\nnamespace App.Screens;\n{store} {Home("public Task<string> Go() => new Store().Of(1);")}");
            if (shared) solution.Library("Shop", files: ("Model/Shelf.cs", shelf)).App("App", references: ["Shop"], files: home);
            else solution.App("App", files: [("Model/Shelf.cs", shelf), home]);

            var built = solution.Build();

            built.Errors.Should().NotContain("error EQ");
            foreach (var (type, module) in new[] { ("Shop.Model.Shelf", "Shelf"), ("App.Screens.Middle", "Middle"), ("App.Screens.Store", "Store") })
                built.Module(module).Should().Contain($".invoke('{type}/{id}', [n]{wait})").And.NotContain("'s body", $"the server runs {module}'s");
        }
    }

    /// <summary>What asks whether a method is an action asks it of an override too: its parameters are values, its body runs
    /// nothing of what the page holds, it answers a contract that stays on the server, a member that calls it goes no further,
    /// and what it returns is what crosses.</summary>
    [Theory]
    [InlineData("[ServerAction] public virtual Task<int> Of(in int n) => Task.FromResult(n);", "", "public override Task<int> Of(in int n) => Task.FromResult(n + 1);",
        "public async Task Go() { var n = 2; await Of(in n); }", "await this.of(n)")]
    [InlineData("[ServerAction] public virtual string Of() => \"n\";", ", IServerPrefetch",
        "Cart? _cart; public Task PrefetchAsync(IServiceProvider services, System.Threading.CancellationToken token) { _cart = new Cart(); return Task.CompletedTask; } public override string Of() => _cart!.Twice().ToString();",
        "public int Go() => _cart!.N;", "{ _cart: { members: {} } }")]
    [InlineData("[ServerAction] public virtual string Of() => \"n\";", ", IStore", "public override string Of() => \"s\";", "public object Go() => Of();", "return this.of();")]
    [InlineData("[ServerAction] public virtual Task<string> Of() => null!;", ", IRun", "Task<string> IRun.Run() => Of(); public override Task<string> Of() => Run(); public Task<string> Run() => Task.FromResult(\"n\");",
        "public Task<string> Go() => ((IRun)this).Run();", "return this.of();")]
    [InlineData("[ServerAction] public virtual object Of() => null!;", "", "public override Bill Of() => new Bill();", "public int Go() { var bill = Of(); return bill.Lines() + bill.Total; }", "of: Rate, own: true")]
    public void AnOverrideOfAServerAction_IsAskedAsOne(string mark, string takes, string members, string use, string written)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic interface IStore {{ [ServerOnly] string Of(); }} public interface IRun {{ Task<string> Run(); }}\n"
            + "public class Cart { public int N { get; set; } public int Twice() => N * 2; } public class Rate { public int N { get; set; } public int Twice() => N * 2; } "
            + "public class Bill { public int N { get; set; } public Rate Rate { get; set; } = new(); public int Total => Rate.Twice(); public int Lines() => N; }\n"
            + $"public class Shelf : StatefulComponent {{ {mark} {Build} }}\n"
            + $"public class Store : Shelf{takes} {{ {members} {use} public override VisualNode Build(ComponentContext context) => Button(\"b\", onPressed: () => {{ var a = Go(); }}); }}\n{Home("")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Store").Should().Contain(written).And.Contain(".invoke('App.Screens.Store/Of', ");
    }

    /// <summary>A name is a constant, read as the server reads it. Written as its text, the stub called an action by the
    /// expression.</summary>
    [Theory]
    [InlineData("Name = Names.Stored", "Kept")]
    [InlineData("Name = nameof(Build)", "Build")]
    [InlineData("Name = \"Ke\" + \"pt\"", "Kept")]
    [InlineData("Name = null", "Of")]
    public void AnActionsName_IsReadAsTheConstantItIs(string stated, string id)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic static class Names {{ public const string Stored = \"Kept\"; }}\n{Home($"[ServerAction({stated})] public string Of() => \"n\";")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Home").Should().Contain($".invoke('App.Screens.Home/{id}', [])");
    }

    /// <summary>A mark that states a wait nobody can honour is told where it is written, once, however many types override
    /// the method.</summary>
    [Fact]
    public void AWaitABaseStates_IsRefusedAtTheBaseAlone()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Shelf : StatefulComponent {{ [ServerAction(TimeoutSeconds = 900)] public virtual string Of() => \"n\"; {Build} }}\n"
            + $"public class Store : Shelf {{ public override string Of() => \"n\"; }}\n{Home("public string Go() => new Store().Of();")}"));

        solution.Build().Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle()
            .Which.Should().Contain("Home.cs(3,").And.Contain("EQ2017").And.Contain("'Shelf.Of'");
    }

    /// <summary>What the browser gets nothing of says nothing: a type no page reaches, an interface nobody takes there, and
    /// one that stays on the server whole.</summary>
    [Theory]
    [InlineData("public class Store { [ServerAction] public string Of() => \"kept\"; }")]
    [InlineData("public interface IStore { [ServerAction] string Of() => \"kept\"; }")]
    [InlineData("[ServerOnly] public class Store { [ServerAction] public string Of() => \"kept\"; }")]
    [InlineData("public class Panel : StatelessComponent { public class Store { [ServerAction] public string Of() => \"kept\"; } " + Build + " }")]
    [InlineData("public class Panel : StatelessComponent { [ServerOnly] public class Store { [ServerAction] public string Of() => \"kept\"; } " + Build + " }")]
    public void AMarkNoModuleHolds_IsNotTold(string source)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{source}\n{Home("")}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Modules.Should().Contain("Home").And.NotContain(module => module.Contains("Store"));
    }
}
