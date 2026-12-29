using eQuantic.UI.Compiler.Tests.ReferencedProjects;
using FluentAssertions;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A <c>[ServerAction]</c> the browser cannot call, or whose answer it cannot read, is refused where C# writes it (#3279). A
/// generic one built, and every call of it failed on the server. Two under one name stopped the server as it started. One that
/// answers with no <c>Task</c> was read as the promise of its answer. What each reads in the browser once it builds is
/// <c>ServerActionAnswerConformanceTests</c>' question, and what the server registers <c>ServerActionMarkConformanceTests</c>'.
/// </summary>
public sealed class AServerActionTheBrowserCannotCallTests
{
    private const string Head = "using System; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks; using eQuantic.UI.Primitives; "
        + "using eQuantic.UI.Components; using static eQuantic.UI.Components.UI;";

    private const string Build = "public override VisualNode Build(ComponentContext context) => Text(\"kept\", TypeRole.BodyM);";

    private const string Of = "[ServerAction] public string Of() => \"a\";";

    /// <summary>Actions the server cannot answer, or cannot keep apart: the types, the member the refusal stands at, marked
    /// with <c>¦</c> in front of it, and what it says.</summary>
    public static TheoryData<string, string, string> NotAnswered => new()
    {
        { "a generic action", "public class Shelf : StatelessComponent { ¦[ServerAction] public Task<T> Of<T>(T n) => null!; @ }", "'Shelf.Of<T>(T)' is marked [ServerAction]*this one is generic*Write one for each type the page asks for." },
        { "a generic action an heir may override", "public class Shelf : StatelessComponent { ¦[ServerAction] public virtual Task<T> Of<T>(T n) => null!; @ }", "'Shelf.Of<T>(T)'*this one is generic*" },
        { "a generic component's", "public class Shelf<T> : StatelessComponent { ¦[ServerAction] public Task<int> Of() => null!; @ }", "'Shelf<T>.Of()'*'Shelf' is generic*override it in one." },
        { "a sealed generic component's", "public sealed class Shelf<T> : Low { ¦[ServerAction] public override Task<int> Of() => null!; } public class Low : StatelessComponent { public virtual Task<int> Of() => null!; @ }", "'Shelf<T>.Of()'*'Shelf' is generic*" },
        { "a component's in a generic one", "public class Shelf<T> : StatelessComponent { public class In : StatelessComponent { ¦[ServerAction] public Task<int> Of() => null!; @ } @ }", "'Shelf<T>.In.Of()'*'In' is generic*" },
        { "an override nobody below a generic component can override", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Shelf<T> : Low { public sealed override Task<int> ¦Of() => null!; }", "'Shelf<T>.Of()' overrides the [ServerAction] 'Low.Of()'*'Shelf' is generic*" },

        { "one that hides its base's", "public class Low : StatelessComponent { [ServerAction] public Task<int> Of() => null!; @ } public class Shelf : Low { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second [ServerAction] under the name 'Of', which 'Low.Of()' has in 'Shelf' too*State a Name for this one, or make the base's virtual and override it." },
        { "one that hides one two above", "public class Low : StatelessComponent { [ServerAction] public Task<int> Of(int n) => null!; @ } public class Mid : Low { } public class Shelf : Mid { [ServerAction] public new Task<string> ¦Of(int m) => null!; }", "'Shelf.Of(int)' is a second*'Low.Of(int)'*" },
        { "two under one Name", "public class Shelf : StatelessComponent { [ServerAction(Name = \"X\")] public Task<int> Of() => null!; [ServerAction(Name = \"X\")] public Task<int> ¦By() => null!; @ }", "'Shelf.By()' is a second [ServerAction] under the name 'X', which 'Shelf.Of()' has*State another Name for one of them." },
        { "one named as another is called", "public class Shelf : StatelessComponent { [ServerAction(Name = \"By\")] public Task<int> Of() => null!; [ServerAction] public Task<int> ¦By() => null!; @ }", "'Shelf.By()' is a second*under the name 'By'*" },
        { "one under a Name its base has", "public class Low : StatelessComponent { [ServerAction(Name = \"X\")] public Task<int> Of() => null!; @ } public class Shelf : Low { [ServerAction(Name = \"X\")] public Task<int> ¦By() => null!; }", "'Shelf.By()' is a second*'Low.Of()' has in 'Shelf' too*" },
        { "one under a Name an override inherits", "public class Low : StatelessComponent { [ServerAction(Name = \"X\")] public virtual Task<int> Of() => null!; @ } public class Shelf : Low { public override Task<int> Of() => null!; [ServerAction(Name = \"X\")] public Task<int> ¦By() => null!; }", "'Shelf.By()' is a second*'Shelf.Of()'*" },
    };

    [Theory]
    [MemberData(nameof(NotAnswered))]
    public void AnActionTheServerCannotAnswer_IsRefusedAtIt(string name, string types, string says) => Refused($"{types} {Page("")}", "EQ2025", says, name);

    /// <summary>What a page does with an action that answers <c>string</c> and no <c>Task</c>, in code that cannot wait for it.</summary>
    [Theory]
    [InlineData("a method", "public string Go() => ¦Of() + \"!\";")]
    [InlineData("a getter", "public string Go => ¦Of();")]
    [InlineData("a field", "private static readonly Home Other = new(); private readonly string _go = ¦Other.Of();")]
    [InlineData("a field written", "private string _go = \"\"; public void Go() { _go = ¦Of(); }")]
    [InlineData("a lambda of an async method", "public async Task Go() { await Task.Yield(); Func<string> go = () => ¦Of(); }")]
    [InlineData("a local function of an async method", "public async Task Go() { await Task.Yield(); string Now() => ¦Of(); Now(); }")]
    [InlineData("behind a guard", "public string? Go(Home? other) => other?¦.Of();")]
    [InlineData("an argument of a call nobody reads", "public void Go() { Console.WriteLine(¦Of()); }")]
    [InlineData("an argument of one that is an action", "[ServerAction] public void Save(string s) { } public void Go() => Save(¦Of());")]
    [InlineData("a query", "public async Task Go(int[] all) { await Task.Yield(); var said = (from n in all select ¦Of()).ToList(); }")]
    [InlineData("a lambda that answers", "public IEnumerable<string> Go(int[] all) => all.Select(n => ¦Of());")]
    [InlineData("a method that answers a Task and is not async", "public Task<string> Go() => Task.FromResult(¦Of());")]
    public void AnAnswerNoCodeCanWaitFor_IsRefusedWhereItIsRead(string name, string members) =>
        Refused(Page($"{Of} {members}"), "EQ2026", "'Home.Of()' is a [ServerAction] that answers 'string' and no Task*read here, in code that is not async*answer 'Task<string>' and await that.", name);

    [Theory]
    [InlineData("a field", "private Func<string>? _go; public async Task Go() { await Task.Yield(); _go = ¦Of; }")]
    [InlineData("through this", "public async Task Go() { await Task.Yield(); Func<string> go = ¦this.Of; }")]
    [InlineData("an argument", "public IEnumerable<string> Go(int[] all) => all.Select(¦By); [ServerAction] public string By(int n) => \"b\";")]
    public void AnActionHandedOnAsADelegateThatAnswers_IsRefused(string name, string members) =>
        Refused(Page($"{Of} {members}"), "EQ2026", "'Home.*' is a [ServerAction] that answers 'string' and no Task*handed on as a delegate*Hand on an async lambda that calls it, or answer 'Task<string>' and await that.", name);

    /// <summary>A call through a contract names no action, so the action is what is told, once.</summary>
    [Theory]
    [InlineData("an interface", "public interface IStore { string Of(); } public class Shelf : StatelessComponent, IStore { [ServerAction] public string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*a call through 'IStore.Of()', which it implements, would read a promise. Have both answer 'Task<string>'*")]
    [InlineData("an interface an heir takes", "public interface IStore { string Of(); } public class Low : StatelessComponent { [ServerAction] public string Of() => \"a\"; @ } public class ¦Shelf : Low, IStore { } public class Last : Shelf, IStore { }", "'Low.Of()'*'IStore.Of()'*")]
    [InlineData("a method it overrides", "public class Low : StatelessComponent { public virtual string Of() => \"n\"; @ } public class Shelf : Low { [ServerAction] public override string ¦Of() => \"a\"; } public class Last : Shelf { public override string Of() => \"b\"; }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("a method two above", "public class Low : StatelessComponent { public virtual string Of() => \"n\"; @ } public class Mid : Low { public override string Of() => \"m\"; } public class Shelf : Mid { [ServerAction] public override string ¦Of() => \"a\"; }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("an abstract one", "public abstract class Low : StatelessComponent { public abstract string Of(); } public class Shelf : Low { [ServerAction] public override string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("one of .NET's", "public class Shelf : StatelessComponent { [ServerAction] public override string ¦ToString() => \"a\"; @ }", "'Shelf.ToString()'*'object.ToString()', which it overrides, would read a promise. Give the action a name of its own.")]
    [InlineData("one of .NET's interfaces", "public class Shelf : StatelessComponent, IComparable<Shelf> { [ServerAction] public int ¦CompareTo(Shelf? other) => 1; @ }", "'Shelf.CompareTo(Shelf?)'*'IComparable<Shelf>.CompareTo(Shelf?)'*")]
    [InlineData("two interfaces, told once", "public interface IStore { string Of(); } public interface IOther { string Of(); } public class Shelf : StatelessComponent, IStore, IOther { [ServerAction] public string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*'IStore.Of()'*")]
    [InlineData("a partial type's two halves", "public interface IStore { string Of(); } public partial class Shelf : StatelessComponent { @ }", "'Shelf.Of()'*'IStore.Of()'*", "public partial class Shelf : IStore { [ServerAction] public string ¦Of() => \"a\"; }")]
    public void AnActionThatAnswersAContractWithNoTask_IsRefusedAtIt(string name, string types, string says, string other = "") => Refused($"{types} {Page("")}", "EQ2026", says, name, other);

    /// <summary>An heir that takes the interface is where each action it inherits is told, by its own name.</summary>
    [Fact]
    public void EachActionAnHeirAnswersAnInterfaceWith_IsTold()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", ($"{Head}\nnamespace App.Screens;\npublic interface IStore {{ string Of(); string By(); }}\n"
            + $"public class Low : StatelessComponent {{ {Of} [ServerAction] public string By() => \"b\"; @ }}\npublic class Shelf : Low, IStore {{ }}\n{Page("")}").Replace("@", Build)));

        Told(solution).Should().HaveCount(2).And.Contain(line => line.Contains("(5,14): error EQ2026: 'Low.Of()'")).And.Contain(line => line.Contains("(5,14): error EQ2026: 'Low.By()'"));
    }

    /// <summary>Two actions of one name that another rule tells are told by it alone.</summary>
    [Theory]
    [InlineData("overloads", "public class Shelf : StatelessComponent { [ServerAction] public Task<int> Of(int n) => null!; [ServerAction] public Task<int> Of(string s) => null!; @ }", "EQ1007")]
    [InlineData("an abstract component's", "public abstract class Low : StatelessComponent { [ServerAction(Name = \"X\")] public Task<int> Of() => null!; [ServerAction(Name = \"X\")] public Task<int> By() => null!; } public class Shelf : Low { @ }", "EQ2012")]
    public void TwoOfAName_AnotherRuleTells_AreToldByItAlone(string name, string types, string code)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{types}\n{Page("public object Go() => new Shelf();")}".Replace("@", Build)));

        Told(solution).Should().NotBeEmpty(name).And.OnlyContain(line => line.Contains($"error {code}: "), name);
    }

    /// <summary>What none of this is a question of.</summary>
    [Theory]
    [InlineData("a Task", "public interface IStore { Task<string> Of(); void Save(); } public class Shelf : StatelessComponent, IStore { [ServerAction] public Task<string> Of() => null!; [ServerAction] public void Save() { } @ }", "public object Go() { IStore s = new Shelf(); s.Save(); return s.Of(); }", "return s.of();")]
    [InlineData("a ValueTask", "", "[ServerAction] public ValueTask<int> By() => new(1); public ValueTask<int> Go() => By();", "return this.by();")]
    [InlineData("a call nobody reads", "", Of + " public void Go() { Of(); _ = Of(); Action then = () => Of(); }", "this.of(); this.of(); let then = () => this.of();")]
    [InlineData("a delegate that answers nothing", "", "[ServerAction] public void Save() { } public Action Go() => Save;", "$eq.delegates.bound(this, this.save)")]
    [InlineData("its name", "", Of + " public string Go() => nameof(Of);", "return 'Of';")]
    [InlineData("a [ServerOnly] contract", "public interface IStore { [ServerOnly] string Of(); } public class Shelf : StatelessComponent, IStore { [ServerAction] public string Of() => \"a\"; @ }", "public object Go() => new Shelf();", "new Shelf()")]
    [InlineData("a method that is no action", "", "public string By() => \"b\"; public string Go() => By();", "return this.by();")]
    [InlineData("an overridden one of a generic component", "public class Low<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Shelf : Low<int> { public override Task<int> Of() => null!; }", "public object Go() => new Shelf().Of();", "new Shelf().of()")]
    [InlineData("an awaited one", "", Of + " public async Task<string> Go() => Of() + \"!\";", "return await this.of() + '!';")]
    [InlineData("an awaited one nobody reads", "", "[ServerAction] public void Save() { } public async Task Go() { await Task.Yield(); Save(); }", "await this.save();")]
    [InlineData("an awaited one behind a guard", "", Of + " public async Task<string?> Go(Home? other) { await Task.Yield(); return other?.Of(); }", "(other == null ? null : (await other.of()))")]
    public void WhatTheBrowserCanCall_Builds(string name, string types, string members, string written)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{types.Replace("@", Build)}\n{Page(members).Replace("@", Build)}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ", name);
        System.Text.RegularExpressions.Regex.Replace(built.Module("Home")!, @"\s+", " ").Should().Contain(written, name);
    }

    /// <summary>An action that hides a method of its base is its own, called by the name its class has it under, whether the
    /// base's is an action or not. The stub had the base's, so a call of the heir's found nothing, and one of the base's ran the
    /// heir's.</summary>
    [Theory]
    [InlineData("[ServerAction]", "[ServerAction(Name = \"Mine\")]", "Mine")]
    [InlineData("", "[ServerAction]", "Of")]
    public void AnActionThatHidesItsBases_HasAStubOfItsOwn(string above, string below, string id)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic class Low : StatelessComponent {{ {above} public Task<int> Of() => null!; {Build} }}\npublic class Shelf : Low {{ {below} public new Task<int> Of() => null!; }}\n"
            + Page("public async Task Go() { var shelf = new Shelf(); await shelf.Of(); await ((Low)shelf).Of(); }").Replace("@", Build)));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Errors.Should().NotContain("error EQ");
        built.Module("Shelf").Should().Contain("async of$1()").And.Contain($".invoke('App.Screens.Shelf/{id}', [])").And.NotContain("async of()");
        built.Module("Low").Should().Contain("async of()");
        built.Module("Home").Should().Contain("await shelf.of$1();").And.Contain("await shelf.of();");
    }

    /// <summary>An <c>in</c> parameter is read off what the browser hands by reference, and its value is what is sent.</summary>
    [Fact]
    public void AnInParameter_IsSentAsItsValue_ThroughAnInterfaceToo()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\npublic interface IStore {{ Task<int> Of(in int n, in System.Threading.CancellationToken token); }}\n"
            + Page("[ServerAction] public Task<int> Of(in int n = 5, in System.Threading.CancellationToken token = default) => null!; public async Task Go() { var x = 1; IStore s = this; await s.Of(in x, default); await Of(x); }")
                .Replace(": StatefulComponent", ": StatefulComponent, IStore").Replace("@", Build)));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Home").Should().Contain("async of(n: { v: number } = { v: 5 }, token: { v: CancellationToken } = { v: $eq.cancellation.none })")
            .And.Contain(".invoke('App.Screens.Home/Of', [n.v], { cancellationTokens: [token.v] })")
            .And.Contain("await s.of({ get v() { return x; } }, ").And.Contain("await this.of({ get v() { return x; } }");
    }

    /// <summary>A wait is a constant of any type C# converts to <c>int</c>. One that is no <c>int</c> was passed over, and the call
    /// kept the runtime's 30 seconds.</summary>
    [Theory]
    [InlineData("short", "120", 120000)]
    [InlineData("ushort", "120", 120000)]
    [InlineData("byte", "120", 120000)]
    [InlineData("sbyte", "120", 120000)]
    [InlineData("char", "'x'", 120000)]
    [InlineData("int", "2 * 60", 120000)]
    [InlineData("short", "601", null)]
    [InlineData("sbyte", "-1", null)]
    public void AWait_IsAConstantOfAnyTypeThatIsAnInt(string type, string value, int? milliseconds)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs",
            $"{Head}\nnamespace App.Screens;\n" + Page($"private const {type} Wait = {value}; [ServerAction(TimeoutSeconds = Wait)] public Task<int> Of() => null!;").Replace("@", Build)));

        var built = solution.Build();

        if (milliseconds is null) built.Errors.Split('\n').Where(line => line.Contains("error EQ")).Should().ContainSingle().Which.Should().Contain("EQ2017");
        else
        {
            built.Errors.Should().NotContain("error EQ");
            built.Module("Home").Should().Contain($".invoke('App.Screens.Home/Of', [], {{ timeoutMs: {milliseconds} }})");
        }
    }

    /// <summary>What an action of another project states, an override of it inherits, by the value C# bound there.</summary>
    [Fact]
    public void AWaitOfAnotherProjectsAction_IsTheOneOfItsOverride()
    {
        using var solution = new Solution()
            .Library("Pack", files: ("Low.cs", $"{Head}\nnamespace Pack;\npublic class Low : StatelessComponent {{ private const short Wait = 90; [ServerAction(Name = \"Kept\", TimeoutSeconds = Wait)] public virtual Task<int> Of() => null!; {Build} }}"))
            .App("App", references: ["Pack"], files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n"
                + $"public class Shelf : Pack.Low {{ public override Task<int> Of() => null!; }}\n{Page("public object Go() => new Shelf().Of();").Replace("@", Build)}"));

        var built = solution.Build();

        built.Errors.Should().NotContain("error EQ");
        built.Module("Shelf").Should().Contain(".invoke('App.Screens.Shelf/Kept', [], { timeoutMs: 90000 })");
    }

    private static IEnumerable<string> Told(Solution solution) => solution.Build().Errors.Split('\n').Where(written => written.Contains("error EQ"));

    private static string Page(string members) => $"public class Home : StatefulComponent {{ {members} @ }}";

    /// <summary>One refusal, at the <c>¦</c> of the code.</summary>
    private static void Refused(string code, string id, string says, string name, string other = "")
    {
        var files = new[] { ("Screens/Home.cs", code), ("Screens/Other.cs", other) }.Where(file => file.Item2.Length > 0)
            .Select(file => (Path: file.Item1, Code: $"{Head}\nnamespace App.Screens;\n{file.Item2.Replace("@", Build)}")).ToArray();
        var marked = files.Single(file => file.Code.Contains('¦'));
        var lines = marked.Code.Split('\n');
        var line = Array.FindIndex(lines, written => written.Contains('¦'));
        var column = lines[line].IndexOf('¦');
        // A member read behind a guard is named by the whole of it, and an attribute without its bracket.
        if (lines[line][column + 1] == '[') column++;
        using var solution = new Solution().App("App", files: [.. files.Select(file => (file.Path, file.Code.Replace("¦", "")))]);

        Told(solution).Should().ContainSingle(name)
            .Which.Should().Contain($"{marked.Path}({line + 1},{column + 1}): error {id}: ").And.Match($"*{says}");
    }
}
