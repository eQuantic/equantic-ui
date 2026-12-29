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
        { "a generic component's", "public class Shelf<T> : StatelessComponent { ¦[ServerAction] public Task<int> Of() => null!; @ }", "'Shelf<T>.Of()'*'Shelf' is generic*override it in each one the page makes." },
        { "a sealed generic component's", "public sealed class Shelf<T> : Low { ¦[ServerAction] public override Task<int> Of() => null!; } public class Low : StatelessComponent { public virtual Task<int> Of() => null!; @ }", "'Shelf<T>.Of()'*'Shelf' is generic*" },
        { "a component's in a generic one", "public class Shelf<T> : StatelessComponent { public class In : StatelessComponent { ¦[ServerAction] public Task<int> Of() => null!; @ } @ }", "'Shelf<T>.In.Of()'*'In' is generic*" },
        { "an override nobody below a generic component can override", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Shelf<T> : Low { public sealed override Task<int> ¦Of() => null!; }", "'Shelf<T>.Of()' overrides the [ServerAction] 'Low.Of()'*'Shelf' is generic*" },

        { "one an heir leaves to its generic base", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class ¦Books : Shelf<string> { } public class Last : Books { }", "'Shelf<string>.Of()' is a [ServerAction] of a generic component*names no type argument. Override 'Shelf<string>.Of()' in 'Books'." },
        { "one left to it past an abstract one", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public abstract class Mid : Shelf<string> { } public class ¦Books : Mid { }", "'Shelf<string>.Of()'*Override 'Shelf<string>.Of()' in 'Books'." },
        { "one overridden by a generic heir alone", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Over<T> : Shelf<T> { public override Task<int> Of() => null!; } public class ¦Books : Over<string> { }", "'Over<string>.Of()'*Override 'Over<string>.Of()' in 'Books'." },
        { "one of a generic component the page makes", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Maker : StatelessComponent { public object Go() => ¦new Shelf<int>(); @ }", "'Shelf<int>.Of()' is a [ServerAction] of a generic component*Make a component that is not generic, derives from this one and overrides it." },
        { "one of a generic component made by its type alone", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Maker : StatelessComponent { public object Go() { Shelf<int> made = ¦new(); return made; } @ }", "'Shelf<int>.Of()'*Make a component that is not generic*" },
        { "one of a generic component an heir calls by its base", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Books : Shelf<int> { public override Task<int> Of() => base.Of(); public async Task Go() => await ¦base.Of(); }", "'Shelf<int>.Of()' is a [ServerAction] of a generic component*Call it from an action of this component, which the server runs." },
        { "one of a generic component an heir hands on by its base", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Books : Shelf<int> { public override Task<int> Of() => null!; public Func<Task<int>> Go() => ¦base.Of; [ServerOnly] public Task<int> By() => base.Of(); }", "'Shelf<int>.Of()'*Call it from an action of this component*" },
        { "one that hides a generic component's", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Books : Shelf<int> { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Books.Of()' is a second [ServerAction] under the name 'Of', which 'Shelf<int>.Of()' has in 'Books' too*Override 'Shelf<int>.Of()' in 'Books' in place of hiding it." },
        { "one that hides a generic component's and answers another type", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Books : Shelf<int> { [ServerAction] public new Task<string> ¦Of() => null!; }", "'Books.Of()' is a second*Override 'Shelf<int>.Of()' in 'Books', and call the 'Of' that hides it there by another name." },
        { "one an heir hides under a Name of its own", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class ¦Books : Shelf<int> { [ServerAction(Name = \"Mine\")] public new Task<int> Of() => null!; }", "'Shelf<int>.Of()' is a [ServerAction] of a generic component*Override 'Shelf<int>.Of()' in 'Books' in place of hiding it." },
        { "one an heir hides with a static", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class ¦Books : Shelf<int> { public static new Task<int> Of() => null!; }", "'Shelf<int>.Of()'*Override 'Shelf<int>.Of()' in 'Books', and call the 'Of' that hides it there by another name." },
        { "one hidden above the heir", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public abstract class Mid : Shelf<string> { public new Task<int> Of() => null!; } public class ¦Books : Mid { }", "'Shelf<string>.Of()'*Override 'Shelf<string>.Of()' in 'Mid' in place of hiding it." },
        { "one that hides a generic component's, overridden below", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Mid : Shelf<int> { [ServerAction] public new virtual Task<int> ¦Of() => null!; } public class Books : Mid { public override Task<int> Of() => null!; }", "'Mid.Of()' is a second*Override 'Shelf<int>.Of()' in 'Mid' in place of hiding it." },
        { "one of a generic component that hides a generic component's, overridden below", "public class Shelf<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Mid<T> : Shelf<T> { [ServerAction] public new virtual Task<int> ¦Of() => null!; } public class Books : Mid<int> { public override Task<int> Of() => null!; }", "'Mid<T>.Of()' is a second*Override 'Shelf<T>.Of()' in 'Mid' in place of hiding it." },
        { "one that hides one it may override", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Shelf : Low { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second*State a Name for this one, or override 'Low.Of()' in 'Shelf' in place of hiding it." },
        { "one that hides one, overridden below twice", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Mid : Low { [ServerAction] public new virtual Task<int> ¦Of() => null!; } public class Shelf : Mid { public override Task<int> Of() => null!; } public class Last : Shelf { public override Task<int> Of() => null!; }", "'Mid.Of()' is a second*" },
        { "one that overrides what an abstract one hides", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public abstract class Mid : Low { public new virtual Task<int> Of() => null!; } public class Shelf : Mid { [ServerAction] public override Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second*State a Name for this one, or override 'Low.Of()' in 'Mid' in place of hiding it." },
        { "one that hides an override it may override", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Mid : Low { public override Task<int> Of() => null!; } public class Shelf : Mid { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second*'Mid.Of()'*, or override 'Mid.Of()' in 'Shelf' in place of hiding it." },
        { "one that hides an override nobody may override", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; @ } public class Mid : Low { public sealed override Task<int> Of() => null!; } public class Shelf : Mid { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second*State a Name for this one, or take the `sealed` off 'Mid.Of()', and override it in 'Shelf' in place of hiding it." },
        { "two that are Equals of other types", "public class A { } public class B { } public class Shelf : StatelessComponent { [ServerAction] public Task<bool> Equals(A a) => null!; [ServerAction] public Task<bool> ¦Equals(B b) => null!; @ }", "'Shelf.Equals(B)' is a second [ServerAction] under the name 'Equals', which 'Shelf.Equals(A)' has*State another Name for one of them." },

        { "one that hides its base's", "public class Low : StatelessComponent { [ServerAction] public Task<int> Of() => null!; @ } public class Shelf : Low { [ServerAction] public new Task<int> ¦Of() => null!; }", "'Shelf.Of()' is a second [ServerAction] under the name 'Of', which 'Low.Of()' has in 'Shelf' too*State a Name for this one, or make 'Low.Of()' virtual, and override it in 'Shelf' in place of hiding it." },
        { "one that hides one two above", "public class Low : StatelessComponent { [ServerAction] public Task<int> Of(int n) => null!; @ } public class Mid : Low { } public class Shelf : Mid { [ServerAction] public new Task<string> ¦Of(int m) => null!; }", "'Shelf.Of(int)' is a second*'Low.Of(int)'*as it starts. State a Name for this one." },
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
    [InlineData("part of what a Task is made from", "public Task<int> Go() => Task.FromResult(¦Of().Length);")]
    [InlineData("the answer of a local function what a Task runs calls", "public Task<string> Go() => Task.Run(() => { string Local() { return ¦Of(); } return Local(); });")]
    [InlineData("part of what a Task answers", "public Task<string> Go() => Task.Run(() => ¦Of() + \"!\");")]
    [InlineData("the test of a branch nobody reads", "public void Go() { _ = ¦Of() == \"a\" ? 1 : 2; }")]
    [InlineData("what a fallback nobody reads stands behind", "public void Go() { _ = ¦Of() ?? \"b\"; }")]
    [InlineData("a member nobody reads", "public void Go() { ¦Of()?.Trim(); }")]
    [InlineData("the guard of an arm nobody reads", "public void Go(int n) { _ = n switch { 1 when ¦Of() == \"a\" => 1, _ => 2 }; }")]
    public void AnAnswerNoCodeCanWaitFor_IsRefusedWhereItIsRead(string name, string members) =>
        Refused(Page($"{Of} {members}"), "EQ2026", "'Home.Of()' is a [ServerAction] that answers 'string' and no Task*read here, in code that is not async*answer 'Task<string>' and await that.", name);

    /// <summary>A cast something is written for runs over the answer, so it reads it, where what it answers is handed to a <c>Task</c> or
    /// to nobody all the same: an enum's number was looked up under the promise, and a <c>long?</c> threw over it.</summary>
    [Theory]
    [InlineData("an enum's number", "Kind", "public Task<int> Go() => Task.FromResult((int)¦Of());")]
    [InlineData("a number's enum", "int", "public Task<Kind> Go() => Task.FromResult((Kind)¦Of());")]
    [InlineData("a nullable of another type", "int", "public Task<long?> Go() => Task.FromResult<long?>(¦Of());")]
    [InlineData("a nullable decimal", "int", "public Task<decimal?> Go() => Task.FromResult((decimal?)¦Of());")]
    [InlineData("the value of a nullable", "int?", "public Task<int> Go() => Task.FromResult((int)¦Of()!);")]
    [InlineData("a tuple of another type", "(int, string)", "public Task<(long, string)> Go() => Task.FromResult<(long, string)>(¦Of());")]
    [InlineData("an enum held as an object", "Kind", "public Task<object> Go() => Task.FromResult<object>(¦Of());")]
    [InlineData("a float held as an object", "float", "public Task<object> Go() => Task.FromResult<object>(¦Of());")]
    [InlineData("a list held as an object", "List<int>", "public Task<object> Go() => Task.FromResult<object>(¦Of());")]
    [InlineData("an array held as a list", "int[]", "public Task<IList<int>> Go() => Task.FromResult<IList<int>>(¦Of());")]
    [InlineData("in what a Task runs", "Kind", "public Task<int> Go() => Task.Run(() => (int)¦Of());")]
    [InlineData("in what the block of one answers", "Kind", "public Task<int> Go() => Task.Run(() => { return (int)¦Of(); });")]
    [InlineData("in a branch", "Kind", "public Task<int> Go(bool b) => Task.FromResult(b ? (int)¦Of() : 1);")]
    [InlineData("around a branch", "Kind", "public Task<int> Go(bool b) => Task.FromResult((int)(b ? ¦Of() : Kind.A));")]
    [InlineData("that nobody reads", "int", "public void Go() { _ = (long?)¦Of(); }")]
    public void AnAnswerACastIsWrittenOver_IsRefusedThere(string name, string answer, string members) =>
        Refused($"public enum Kind {{ A, B }} {Page($"[ServerAction] public {answer} Of() => default!; {members}")}", "EQ2026", $"'Home.Of()' is a [ServerAction] that answers '{answer}' and no Task*read here, in code that is not async*", name);

    /// <summary>C# allows no <c>await</c> in the filter of a <c>catch</c>, in async code or not, so none is written there: a module that
    /// held one did not load.</summary>
    [Theory]
    [InlineData("a filter", "public async Task Go() { try { await Task.Yield(); } catch (Exception) when (¦Of() == \"a\") { } }")]
    [InlineData("a filter of an async lambda", "public Func<Task> Go() => async () => { try { await Task.Yield(); } catch (Exception e) when (e.Message.Length > 0 && ¦Of() == \"a\") { } };")]
    public void AnAnswerReadInAFilter_IsRefusedThere(string name, string members) =>
        Refused(Page($"{Of} {members}"), "EQ2026", "'Home.Of()'*read in the filter of a `catch`*Read it in async code before the `try`, and ask the filter of what it answered.", name);

    /// <summary>The screen is drawn when what <c>SetState</c> runs comes back, and it waits for no lambda and no method.</summary>
    [Theory]
    [InlineData("a lambda", "private string _s = \"\"; public Action Go() => () => SetState(() => _s = ¦Of());")]
    [InlineData("a lambda of an async method", "private string _s = \"\"; public async Task Go() { await Task.Yield(); SetState(delegate { _s = ¦Of(); }); }")]
    [InlineData("an async lambda", "private string _s = \"\"; public Action Go() => () => SetState(async () => _s = ¦Of());")]
    [InlineData("a lambda of a branch", "private string _s = \"\"; public void Go(bool b) => SetState(b ? async () => _s = ¦Of() : () => { });")]
    [InlineData("a lambda a fallback stands behind", "private string _s = \"\"; public void Go(Action? run) => SetState(run ?? (async () => _s = ¦Of()));")]
    [InlineData("a lambda of an arm", "private string _s = \"\"; public void Go(int n) => SetState(n switch { 1 => (async () => _s = ¦Of()), _ => () => { } });")]
    [InlineData("an async method", "private string _s = \"\"; private async void Fill() { await Task.Yield(); _s = Of(); } public void Go() => SetState(¦Fill);", "'Fill', which SetState")]
    [InlineData("an async method of a branch", "private string _s = \"\"; private async void Fill() => _s = Of() + \"!\"; public void Go(bool b) => SetState(b ? ¦Fill : () => { });", "'Fill', which SetState")]
    [InlineData("an async local function", "private string _s = \"\"; public void Go() { async void Now() => _s = Of(); SetState(¦Now); }", "'Now', which SetState")]
    public void AnAnswerReadWhileTheStateIsSet_IsRefusedThere(string name, string members, string by = "what SetState") =>
        Refused(Page($"{Of} {members}"), "EQ2026", $"'Home.Of()'*read in {by} runs, it would come after the screen is drawn. Read it before, in an async method or lambda, and set the state with what it answered.", name);

    /// <summary>The method is the one that is written, however its component is closed over a type and wherever its body stands.</summary>
    [Theory]
    [InlineData("of a generic base", "public class Grid<T> : StatefulComponent { protected string _s = \"\"; [ServerAction] public virtual string Of() => \"a\"; protected async void Fill() { await Task.Yield(); _s = Of(); } @ }", "public class Home : Grid<int> { [ServerAction] public override string Of() => \"b\"; public void Go() => SetState(¦Fill); }", "'Grid<T>.Of()'")]
    [InlineData("a generic one", "", "public class Home : StatefulComponent { private string _s = \"\"; [ServerAction] public string Of() => \"a\"; private async void Fill<T>() { await Task.Yield(); _s = Of(); } public void Go() => SetState(¦Fill<int>); @ }", "'Home.Of()'")]
    [InlineData("a generic local function", "", "public class Home : StatefulComponent { private string _s = \"\"; [ServerAction] public string Of() => \"a\"; public void Go() { async void Fill<T>() => _s = Of(); SetState(¦Fill<int>); } @ }", "'Home.Of()'")]
    [InlineData("a partial one", "", "public partial class Home : StatefulComponent { private string _s = \"\"; [ServerAction] public string Of() => \"a\"; private partial void Fill(); private async partial void Fill() { await Task.Yield(); _s = Of(); } public void Go() => SetState(¦Fill); @ }", "'Home.Of()'")]
    public void AMethodThatReadsAnAnswerWhileTheStateIsSet_IsLookedInto(string name, string above, string page, string action) =>
        Refused($"{above} {page}", "EQ2026", $"{action}*read in 'Fill', which SetState runs, it would come after the screen is drawn.*", name);

    [Theory]
    [InlineData("a field", "private Func<string>? _go; public async Task Go() { await Task.Yield(); _go = ¦Of; }")]
    [InlineData("through this", "public async Task Go() { await Task.Yield(); Func<string> go = ¦this.Of; }")]
    [InlineData("an argument", "public IEnumerable<string> Go(int[] all) => all.Select(¦By); [ServerAction] public string By(int n) => \"b\";")]
    public void AnActionHandedOnAsADelegateThatAnswers_IsRefused(string name, string members) =>
        Refused(Page($"{Of} {members}"), "EQ2026", "'Home.*' is a [ServerAction] that answers 'string' and no Task*handed on as a delegate*Call it in an async method or lambda and hand on what it answered, or answer 'Task<string>' and await that.", name);

    /// <summary>A call through a contract names no action, so the action is what is told, once.</summary>
    [Theory]
    [InlineData("an interface", "public interface IStore { string Of(); } public class Shelf : StatelessComponent, IStore { [ServerAction] public string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*a call through 'IStore.Of()', which it implements, would read a promise. Have both answer 'Task<string>', or give the action a name of its own. Where only code of the server calls 'IStore.Of()', mark that one [ServerOnly].")]
    [InlineData("an interface an heir takes", "public interface IStore { string Of(); } public class Low : StatelessComponent { [ServerAction] public string ¦Of() => \"a\"; @ } public class Shelf : Low, IStore { } public class Last : Shelf, IStore { }", "'Low.Of()'*'IStore.Of()', which it implements for 'Shelf', would read a promise*")]
    [InlineData("an interface two heirs take", "public interface IStore { string Of(); } public class Low : StatelessComponent { [ServerAction] public string ¦Of() => \"a\"; @ } public class Shelf : Low, IStore { } public class Books : Low, IStore { }", "'Low.Of()'*'IStore.Of()', which it implements for '*")]
    [InlineData("an interface taken again by an heir that overrides it", "public interface IStore { string Of(); } public class Low : StatelessComponent, IStore { [ServerAction] public virtual string ¦Of() => \"a\"; @ } public class Shelf : Low, IStore { public override string Of() => \"b\"; }", "'Low.Of()'*'IStore.Of()', which it implements, would*")]
    [InlineData("a method it overrides", "public class Low : StatelessComponent { public virtual string Of() => \"n\"; @ } public class Shelf : Low { [ServerAction] public override string ¦Of() => \"a\"; } public class Last : Shelf { public override string Of() => \"b\"; }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("a method two above", "public class Low : StatelessComponent { public virtual string Of() => \"n\"; @ } public class Mid : Low { public override string Of() => \"m\"; } public class Shelf : Mid { [ServerAction] public override string ¦Of() => \"a\"; }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("an abstract one", "public abstract class Low : StatelessComponent { public abstract string Of(); } public class Shelf : Low { [ServerAction] public override string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*'Low.Of()', which it overrides*")]
    [InlineData("one of .NET's", "public class Shelf : StatelessComponent { [ServerAction] public override string ¦ToString() => \"a\"; @ }", "'Shelf.ToString()'*'object.ToString()', which it overrides, would read a promise. Give the action a name of its own.")]
    [InlineData("one of .NET's interfaces", "public class Shelf : StatelessComponent, IComparable<Shelf> { [ServerAction] public int ¦CompareTo(Shelf? other) => 1; @ }", "'Shelf.CompareTo(Shelf?)'*'IComparable<Shelf>.CompareTo(Shelf?)'*")]
    [InlineData("two interfaces, told once", "public interface IStore { string Of(); } public interface IOther { string Of(); } public class Shelf : StatelessComponent, IStore, IOther { [ServerAction] public string ¦Of() => \"a\"; @ }", "'Shelf.Of()'*'IStore.Of()'*")]
    [InlineData("a partial type's two halves", "public interface IStore { string Of(); } public partial class Shelf : StatelessComponent { @ }", "'Shelf.Of()'*'IStore.Of()'*", "public partial class Shelf : IStore { [ServerAction] public string ¦Of() => \"a\"; }")]
    public void AnActionThatAnswersAContractWithNoTask_IsRefusedAtIt(string name, string types, string says, string other = "") => Refused($"{types} {Page("")}", "EQ2026", says, name, other);

    /// <summary>Each action an heir answers an interface with is told, at the action.</summary>
    [Fact]
    public void EachActionAnHeirAnswersAnInterfaceWith_IsTold()
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", ($"{Head}\nnamespace App.Screens;\npublic interface IStore {{ string Of(); string By(); }}\n"
            + $"public class Low : StatelessComponent {{ {Of} [ServerAction] public string By() => \"b\"; @ }}\npublic class Shelf : Low, IStore {{ }}\n{Page("")}").Replace("@", Build)));

        Told(solution).Should().HaveCount(2).And.Contain(line => line.Contains("(4,70): error EQ2026: 'Low.Of()'")).And.Contain(line => line.Contains("error EQ2026: 'Low.By()'"));
    }

    /// <summary>What another rule tells of an action is told by it alone.</summary>
    [Theory]
    [InlineData("overloads", "public class Shelf : StatelessComponent { [ServerAction] public Task<int> Of(int n) => null!; [ServerAction] public Task<int> Of(string s) => null!; @ }", "EQ1007")]
    [InlineData("an abstract component's", "public abstract class Low : StatelessComponent { [ServerAction(Name = \"X\")] public Task<int> Of() => null!; [ServerAction(Name = \"X\")] public Task<int> By() => null!; } public class Shelf : Low { @ }", "EQ2012")]
    [InlineData("an abstract generic component's, left by its heir", "public abstract class Low<T> : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; } public class Shelf : Low<int> { @ }", "EQ2012")]
    [InlineData("an abstract component's, through an interface", "public interface IStore { string Of(); } public abstract class Low : StatelessComponent, IStore { [ServerAction] public string Of() => null!; } public class Shelf : Low { @ }", "EQ2012")]
    [InlineData("a generic component's, read by an heir's base", "public class Low<T> : StatelessComponent { [ServerAction] public virtual string Of() => \"a\"; @ } public class Shelf : Low<int> { public override string Of() => \"b\"; public string By() => base.Of(); }", "EQ2025")]
    public void WhatAnotherRuleTells_IsToldByItAlone(string name, string types, string code)
    {
        using var solution = new Solution().App("App", files: ("Screens/Home.cs", $"{Head}\nnamespace App.Screens;\n{types}\n{Page("public object Go() => new Shelf();")}".Replace("@", Build)));

        Told(solution).Should().NotBeEmpty(name).And.OnlyContain(line => line.Contains($"error {code}: "), name);
    }

    /// <summary>What none of this is a question of.</summary>
    [Theory]
    [InlineData("a Task", "public interface IStore { Task<string> Of(); void Save(); } public class Shelf : StatelessComponent, IStore { [ServerAction] public Task<string> Of() => null!; [ServerAction] public void Save() { } @ }", "public object Go() { IStore s = new Shelf(); s.Save(); return s.Of(); }", "return s.of();")]
    [InlineData("a ValueTask", "", "[ServerAction] public ValueTask<int> By() => new(1); public ValueTask<int> Go() => By();", "return this.by();")]
    [InlineData("a call nobody reads", "", Of + " public void Go() { Of(); _ = Of(); Action then = () => Of(); }", "this.of(); this.of(); let then = () => this.of();")]
    [InlineData("a branch nobody reads", "", Of + " public void Go(bool b, string? s, int n) { _ = b ? Of() : Of(); _ = s ?? Of(); _ = (object)Of(); }", "b ? this.of() : this.of(); s ?? this.of(); this.of();")]
    [InlineData("an arm nobody reads", "", Of + " public void Go(int n) { _ = n switch { 1 => Of(), _ => \"\" }; }", "(() => { const $s = n; if ($s === 1) return this.of(); return ''; })();")]
    [InlineData("the answer of a Task", "", Of + " public Task<string> Go(bool b) => Task.FromResult(b ? Of() : \"x\");", "return Promise.resolve(b ? this.of() : 'x');")]
    [InlineData("the answer of a Task, through a cast nothing is written for", "public record struct Pt(int X);", "[ServerAction] public char C() => 'c'; [ServerAction] public IReadOnlyList<int> L() => []; [ServerAction] public Pt P() => new(1); [ServerAction] public int N() => 1; public Task<object> A() => Task.FromResult<object>(C()); public Task<IEnumerable<int>> B() => Task.FromResult<IEnumerable<int>>(L()); public Task<Pt?> D() => Task.FromResult<Pt?>(P()); public Task<int?> E() => Task.FromResult<int?>(N()); public Task<IFormattable> F() => Task.FromResult<IFormattable>(N());",
        "a() { return Promise.resolve(this.c()); } async b() { return Promise.resolve(this.l()); } async d() { return Promise.resolve(this.p()); } async e() { return Promise.resolve(this.n()); } async f() { return Promise.resolve(this.n()); }")]
    [InlineData("what a Task runs", "", Of + " public async Task<string> Go() => await Task.Run(() => Of()) + await Task.Run(() => { return Of(); }) + await Task.Run(Of);", "await Promise.resolve().then(() => this.of()) + await Promise.resolve().then(() => { return this.of(); }) + await Promise.resolve().then($eq.delegates.bound(this, this.of))")]
    [InlineData("what a Task runs, answered from within a branch", "", Of + " public Task<string> Go(bool b) => Task.Run(() => { if (b) { return Of(); } return \"x\"; });", "if (b) { return this.of(); } return 'x'; })")]
    [InlineData("one nobody reads while the state is set", "", "private int _n; [ServerAction] public void Save() { } public void Go() { SetState(() => Save()); SetState(async () => { Save(); _n++; }); }", "this.setState(() => this.save()); this.setState(async () => { this.save(); this._n = this._n + 1 | 0; });")]
    [InlineData("an async method SetState runs that reads none", "", "private int _n; [ServerAction] public void Save() { } private async void Fill() { Save(); Func<Task<string>> later = async () => Of(); await Task.Yield(); _n++; } public void Go() { SetState(Fill); Action then = Fill; } " + Of, "this.setState($eq.delegates.bound(this, this.fill));")]
    [InlineData("an async method that reads one, run by nobody that draws", "", "private string _s = \"\"; private async void Fill() => _s = Of(); public void Go() { Fill(); Action then = Fill; } " + Of, "this._s = await this.of()")]
    [InlineData("a base's action that is no generic component's", "public class Low : StatelessComponent { [ServerAction] public virtual Task<int> Of() => null!; public virtual int By() => 1; @ } public class Mid<T> : Low { public override int By() => base.By(); }", "public object Go() => new Kin(); public class Kin : Low { public override Task<int> Of() => null!; public async Task<int> Go() => await base.Of(); }", "new Home$Kin()")]
    [InlineData("a switch that waits", "", Of + " public async Task<string> Go(int n) => n switch { 1 when Of() == \"a\" => \"b\", 2 => throw new Exception(Of()) };", "return (await (async () => { const $s = n; if (($s === 1) && (await this.of() === 'a')) return ['b']; if ($s === 2) return [$eq.exceptions.raise($eq.exceptions.create(['System.Exception'], await this.of()))]; return [null]; })())[0];")]
    [InlineData("a SetState of the app's own", "public class Host { public void SetState(Action run) { } }", "private string _s = \"\"; " + Of + " public void Go() => new Host().SetState(async () => _s = Of());", "setState(async () => this._s = await this.of())")]
    [InlineData("a generic component that inherits its action", "public class Low : StatelessComponent { [ServerAction] public Task<int> Of() => null!; @ } public class Shelf<T> : Low { }", "public object Go() => new Shelf<int>();", "new Shelf()")]
    [InlineData("a sequence, beside a type whose own walk stays on the server", "public class Mine : IEnumerable<int> { [ServerOnly] public IEnumerator<int> GetEnumerator() { yield return 1; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() { yield return 1; } }", "[ServerAction] public IEnumerable<int> All() => null!; public async Task<int> Go() { await Task.Yield(); var s = 0; foreach (var n in All()) s += n; return s; }", "sequenceWalk(await this.all())")]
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
