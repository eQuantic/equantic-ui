using System;
using System.Linq;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Compiler.Tests.HeldPage;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// What becomes of an object a page that prefetches holds (#2922): the browser's own is given what the server's shows, or
/// one is made by its class's constructor, and a prefetch that leaves in one what no wire carries is EQ2021, naming the
/// member and where to make it instead.
/// </summary>
public class HeldObjectsTests
{
    /// <summary>
    /// A hand of the host, a form's controller, a focus node, an editor's or a sheet's, does not cross: the constructor that
    /// made it runs in the browser too. What a prefetch does to one is EQ2117, the generator's to say (<c>HostHandTests</c>),
    /// so eqc says nothing of its own.
    /// </summary>
    [Theory]
    [InlineData("FormController _held = new();", "")]
    [InlineData("FormController _held = new();", "_held.Set(\"email\", \"a\");")]
    [InlineData("FocusNode _held = new();", "")]
    [InlineData("FocusNode[] _held = [new(), new()];", "_held[1].RequestFocus();")]
    [InlineData("CodeEditorController _held = new(\"a\");", "")]
    [InlineData("SheetController? _held;", "_held = new SheetController(4, 3);")]
    [InlineData("Dictionary<string, FormController> _held = new();", "")]
    public void AHandOfTheHost_IsTheBrowsersOwn(string field, string work)
    {
        var page = Page(field, "_team = \"core\"; " + work, "return new Text(_team);");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("return { _team: 'declared' };", "the map names what the browser takes from the server, and no more");
    }

    /// <summary>
    /// A class of the app's own that keeps to itself what the browser reads: a field no member shows, one a method alone
    /// answers, a parameter its primary constructor captured, a delegate, and one a base class keeps.
    /// </summary>
    [Theory]
    [InlineData("public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public string Said() => Owner + _seen; }",
        "_cart = new Cart(); _cart.See();", "a Cart keeps '_seen' to itself, and 'Said' reads it in the browser")]
    [InlineData("public sealed class Cart(string key) { public string Owner { get; set; } = \"\"; public string Said() => Owner + key; }",
        "_cart = new Cart(\"k\");", "a Cart keeps 'key' to itself, and 'Said' reads it in the browser")]
    [InlineData("public sealed class Cart { public Func<string>? Name { get; set; } public string Said() => Name?.Invoke() ?? \"none\"; }",
        "_cart = new Cart { Name = () => \"a\" };", "a Cart keeps 'Name' to itself, and 'Said' reads it in the browser")]
    [InlineData("public sealed class Cart { private readonly FormController _form = new(); public string Owner { get; set; } = \"\"; public bool Check() { var ok = _form.Validate(); return ok; } public string Said() => Owner + _form.Valid; }",
        "_cart = new Cart(); var ok = _cart.Check();", "a Cart keeps '_form' to itself, and 'Said' reads it in the browser")]
    [InlineData("public abstract class Kept { private int _seen; public void See() => _seen++; protected int Seen() => _seen; } public sealed class Cart : Kept { public string Said() => \"n\" + Seen(); }",
        "_cart = new Cart(); _cart.See();", "a Cart keeps '_seen' to itself, and 'Seen' reads it in the browser")]
    public void AClassThatKeepsToItselfWhatTheBrowserReads_IsRefused(string type, string work, string why)
    {
        var page = Page("Cart? _cart;", work, "return new Text(_cart?.Said() ?? \"none\");", type);

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain(why);
    }

    /// <summary>What C# calls with no name in the code, the <c>Add</c> of an element and a <c>GetAwaiter</c>, runs in the browser too (#3286, #3294).</summary>
    [Theory]
    [InlineData("Told told = [_cart]; return new Text(told.All);", "Said")]
    [InlineData("return new Text(new Told { _cart }.All);", "Said")]
    [InlineData("return new Shown { _cart };", "Said")]
    [InlineData("Shown shown = [_cart]; return shown;", "Said")]
    [InlineData("async Task Ask() { _team = await _cart! + \"\"; } _ = Ask(); return new Text(_team);", "GetAwaiter")]
    public void WhatCSharpCallsForTheCode_ReadsWhatTheClassKeepsToo(string build, string reader)
    {
        var page = Page("Cart? _cart;", "_cart = new Cart(); _cart.See();", build,
            "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public string Said() => Owner + _seen; "
            + "public System.Runtime.CompilerServices.TaskAwaiter<int> GetAwaiter() => Task.FromResult(_seen).GetAwaiter(); } "
            + "public sealed class Told : IEnumerable<Cart?> { public string All = \"\"; public void Add(Cart? cart) => All += cart?.Said(); "
            + "public IEnumerator<Cart?> GetEnumerator() { yield break; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); } "
            + "public sealed class Shown : StatelessComponent, IEnumerable<Cart?> { private readonly List<Cart?> _its = new(); public void Add(Cart? cart) => _its.Add(cart); "
            + "public override VisualNode Build(ComponentContext context) => new Text(_its[0]!.Said()); "
            + "public IEnumerator<Cart?> GetEnumerator() { yield break; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle(string.Join("\n", page.Errors)).Which.Message
            .Should().Contain($"a Cart keeps '_seen' to itself, and '{reader}' reads it in the browser");
    }

    /// <summary>
    /// The same work reached another way: through a local, a helper of the page, one the object is handed to whether its
    /// answer is read or not, an extension, a constructor and what it made, a property and a method that answer with the
    /// object, a method group and a delegate, a pattern's name, a loop that takes its items apart, another method of the
    /// server's, and a service, whose code is not there to read. The prefetch is read wherever it goes.
    /// </summary>
    [Theory]
    [InlineData("var cart = _cart; cart.See();", "")]
    [InlineData("Fill();", "private void Fill() => _cart.See();")]
    [InlineData("Fill(_cart);", "private static void Fill(Cart cart) => cart.See();")]
    [InlineData("_team = Told(_cart);", "private static string Told(Cart cart) { cart.See(); return cart.Owner; }")]
    [InlineData("_team = Told(1, cart: _cart);", "private string Told(int times, Cart cart) => Again(cart); private string Again(Cart cart) { cart.See(); return \"\"; }")]
    [InlineData("_cart.SeeTwice();", "")]
    [InlineData("_team = _cart.Seen();", "")]
    [InlineData("_team = Carts.Seen(_cart);", "")]
    [InlineData("new Reader(_cart).Read();", "")]
    [InlineData("var reader = new Reader(_cart); reader.Read();", "")]
    [InlineData("_ = new Eager(_cart);", "")]
    [InlineData("Current.See();", "private Cart Current => _cart;")]
    [InlineData("Found().See();", "private Cart Found() { return _cart; }")]
    [InlineData("_team = Store.Save(_cart);", "private static IStore Store => null!;")]
    [InlineData("new List<string> { \"a\" }.ForEach(_cart.Take);", "")]
    [InlineData("Task.Run(Fill);", "private void Fill() => _cart.See();")]
    [InlineData("Action<Cart> fill = cart => cart.See(); fill(_cart);", "")]
    [InlineData("switch (_cart) { case { } cart: cart.See(); break; }", "")]
    [InlineData("if (_cart is { } cart) cart.See();", "")]
    [InlineData("foreach (var (key, cart) in new Dictionary<string, Cart> { [\"a\"] = _cart }) cart.See();", "")]
    [InlineData("_team = \"a\";", "[ServerOnly] public void Refresh() => _cart.See();")]
    public void WorkReachedAnotherWay_IsReadToo(string work, string helper)
    {
        var page = Page($"Cart _cart = new(); {helper}", work, "return new Text(_cart.Said());",
            "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public void Take(string line) => _seen++; public string Said() => Owner + _seen; } "
            + "public static class Carts { public static void SeeTwice(this Cart cart) { cart.See(); cart.See(); } public static string Seen(this Cart cart) { cart.See(); return cart.Owner; } } "
            + "public sealed class Reader(Cart cart) { public void Read() => cart.See(); } public sealed class Eager { public Eager(Cart cart) => cart.See(); } "
            + "public interface IStore { string Save(Cart cart); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_cart'").And.Contain("'_seen'");
    }

    /// <summary>What only asks the object something leaves it as the constructor made it, on both sides. It crosses all the
    /// same, with what it shows: a key its constructor draws is the server's then, and not another.</summary>
    [Theory]
    [InlineData("_team = _cart.Said();", "")]
    [InlineData("_team = Told(_cart);", "private static string Told(Cart cart) => cart.Said();")]
    [InlineData("_team = Told(_cart, 2);", "private static string Told(Cart cart, int left) => left == 0 ? cart.Owner : Told(cart, left - 1);")]
    [InlineData("Log(_cart.Owner);", "private static void Log(string text) => Console.WriteLine(text);")]
    [InlineData("Console.WriteLine(_cart);", "")]
    public void AskingTheObject_IsNoWorkOnIt(string work, string helper)
    {
        var page = Page($"Cart _cart = new(); {helper}", work, "return new Text(_cart.Said());",
            "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public string Said() => Owner + _seen; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_cart: { same: { of: Cart, own: true, with: [], members: {} } }");
    }

    /// <summary>An ordering by a key compares the keys and asks an element nothing, where <c>Distinct</c> asks each its
    /// <c>Equals</c>, and with it what that reads.</summary>
    [Theory]
    [InlineData("_lines.OrderBy(line => line.N).ThenByDescending(line => line.N).ToList()[0].N", false)]
    [InlineData("_lines.MinBy(line => line.N)!.N", false)]
    [InlineData("_lines.Distinct().ToList()[0].N", true)]
    public void AnOrderingByAKey_ReadsNothingOfWhatItsElementKeeps(string asked, bool reads)
    {
        var page = Page("List<Line> _lines = new();", "var line = new Line(); line.See(); _lines.Add(line);", $"return new Text($\"{{{asked}}}\");",
            "public sealed class Line { private int _version; public int N { get; set; } public void See() => _version++; "
            + "public override bool Equals(object? other) => other is Line line && line._version == _version; public override int GetHashCode() => _version; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().HaveCount(reads ? 1 : 0);
    }

    /// <summary>A class the keys are made of compares itself in the browser, so one that arrives is built again there: it is the
    /// key, an item of one, or what a key held as an <c>object</c> was before. What another key of the row is stays as it came.</summary>
    [Theory]
    [InlineData("_rows.OrderBy(row => row.Weight).First().N", true)]
    [InlineData("_rows.OrderBy(row => (row.N, row.Weight)).First().N", true)]
    [InlineData("_rows.OrderBy(row => (object)row.Weight).First().N", true)]
    [InlineData("_rows.OrderBy(row => row.N).ThenBy(row => { return (IComparable)row.Weight; }).First().N", true)]
    [InlineData("_rows.MinBy(row => row.N > 1 ? (object)row.N : row.Weight)!.N", true)]
    [InlineData("_rows.OrderBy(row => row.N).First().N", false)]
    [InlineData("_rows.OrderBy(row => (object)row.N).First().N", false)]
    public void AClassAnOrderingCompares_IsBuiltAgainInTheBrowser(string asked, bool built)
    {
        var page = Page("List<Row> _rows = new();", "_rows.Add(new Row());", $"return new Text($\"{{{asked}}}\");",
            "public sealed class Row { public int N { get; set; } public Weight Weight { get; set; } = new(); } "
            + "public sealed class Weight : IComparable { public int Grams { get; set; } public int CompareTo(object? other) => Grams.CompareTo((other as Weight)?.Grams ?? 0); }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Contains("of: Weight").Should().Be(built, page.TypeScript);
    }

    /// <summary>A write inside a struct a class keeps is a change of what it keeps, as one of its field is.</summary>
    [Fact]
    public void AStructAClassKeepsAndWritesInto_IsItsOwnState()
    {
        var page = Page("Cart? _cart;", "_cart = new Cart(); _cart.Grow();", "return new Text(_cart?.Said() ?? \"none\");",
            "public struct Size { public int Width; } public sealed class Cart { private Size _size; public string Owner { get; set; } = \"\"; public void Grow() => _size.Width = 3; public string Said() => Owner + _size.Width; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("a Cart keeps '_size' to itself");
    }

    /// <summary>
    /// What a constructor does not make again from what arrives: a field it feeds from what a setter then changed, one it
    /// draws at random, one a static method restores, one a member shows through a cast or a stand-in for a null, the store
    /// below an override with no setter, and one a setter works out from what the object held.
    /// </summary>
    [Theory]
    [InlineData("public sealed class Cart(string name) { private readonly string _original = name; public string Name { get; set; } = name; public string Said() => _original + Name; }",
        "_cart = new Cart(\"a\") { Name = \"b\" };", "a Cart keeps '_original' to itself")]
    [InlineData("public sealed class Cart { private readonly Guid _key = Guid.NewGuid(); public string Owner { get; set; } = \"\"; public string Said() => Owner + _key; }",
        "_cart = new Cart { Owner = \"a\" };", "a Cart keeps '_key' to itself")]
    [InlineData("public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public static Cart Restore(string owner, int seen) => new() { Owner = owner, _seen = seen }; public string Said() => Owner + _seen; }",
        "_cart = Cart.Restore(\"a\", 3);", "a Cart keeps '_seen' to itself")]
    [InlineData("public enum Status { Open, Paid } public sealed class Cart(int status) { private int _status = status; public Status Status => (Status)_status; public string Said() => $\"{_status == 1}\"; }",
        "_cart = new Cart(1);", "a Cart keeps '_status' to itself")]
    [InlineData("public sealed class Cart(double score) { private readonly double _score = score; public int Score => (int)_score; public string Said() => $\"{_score}\"; }",
        "_cart = new Cart(2.7);", "a Cart keeps '_score' to itself")]
    [InlineData("public sealed class Cart(string? name) { private readonly string? _name = name; public string Name => _name ?? \"none\"; public string Said() => $\"{_name is null}\"; }",
        "_cart = new Cart(null);", "a Cart keeps '_name' to itself")]
    [InlineData("public class Named { public virtual string Name { get; set; } = \"p\"; } public sealed class Cart : Named { public override string Name => base.Name.ToUpperInvariant(); public string Said() => \"hi \" + Name; }",
        "_cart = new Cart(); _cart.Name = \"ada\";", "a Cart keeps 'Name' to itself")]
    [InlineData("public class Named { public virtual string Name { get; set; } = \"p\"; } public sealed class Cart : Named { public override string Name => \"cart\"; public string Said() => base.Name; }",
        "_cart = new Cart(); _cart.Name = \"ada\";", "a Cart keeps 'Name' to itself")]
    [InlineData("public class Named { public virtual string Name { get; set; } = \"p\"; } public sealed class Cart : Named { [System.Text.Json.Serialization.JsonIgnore] public override string Name { get; set; } = \"q\"; public string Said() => \"hi \" + Name; }",
        "_cart = new Cart(); _cart.Name = \"ada\";", "a Cart keeps 'Name' to itself")]
    [InlineData("public sealed class Cart { private int _times; private string _owner = \"\"; public string Owner { get => _owner; set { _owner = value; _times++; } } public string Said() => Owner + _times; }",
        "_cart = new Cart(); _cart.Owner = \"a\"; _cart.Owner = \"b\";", "a Cart keeps '_times' to itself")]
    public void WhatNoConstructionMakesAgain_IsRefused(string type, string work, string why)
    {
        var page = Page("Cart? _cart;", work, "return new Text(_cart?.Said() ?? \"none\");", type);

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain(why);
    }

    /// <summary>A collection expression over a class of the app's constructs it, as <c>new</c> does, and is asked what <c>new</c> is.</summary>
    [Theory]
    [InlineData("private readonly Ids _ids = new Ids { 1 };")]
    [InlineData("private readonly Ids _ids = [1];")]
    [InlineData("private readonly Ids _ids = [];")]
    public void WhatTheClassOfACollectionStartsWith_IsReadToo(string held)
    {
        var page = Page("Cart? _cart;", "_cart = new Cart { Owner = \"a\" };", "return new Text(_cart?.Said() ?? \"none\");",
            $"public sealed class Cart {{ {held} public string Owner {{ get; set; }} = \"\"; public string Said() => Owner + _ids.Key; }} "
            + "public sealed class Ids : IEnumerable<int> { public Guid Key = Guid.NewGuid(); public void Add(int x) { } "
            + "public IEnumerator<int> GetEnumerator() { yield break; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle(string.Join("\n", page.Errors)).Which.Message.Should().Contain("a Cart keeps '_ids' to itself");
    }

    /// <summary>An empty collection expression over a class of the app's is the object <c>new()</c> is, which the browser holds: only a list
    /// or a set of .NET's holds nothing there, and what arrives makes its items.</summary>
    [Theory]
    [InlineData("Shelf<Named>", "new()", true)]
    [InlineData("Shelf<Named>", "[]", true)]
    [InlineData("List<Named>", "new()", false)]
    [InlineData("List<Named>", "[]", false)]
    public void AnEmptyCollectionOfAClass_IsTheObjectNewIs(string type, string empty, bool refused)
    {
        var page = Page($"{type} _all = {empty};", "_all = [new Named(\"A\")];", "return new Text(string.Concat(_all.Select(one => one.Said())));",
            "public sealed class Named { public Named(string owner) { Owner = owner; _low = owner.ToLower(); } private readonly string _low; public string Owner { get; } public string Said() => _low; } "
            + "public sealed class Shelf<T> : IEnumerable<T> { public List<T> Its = new(); public void Add(T one) => Its.Add(one); "
            + "public IEnumerator<T> GetEnumerator() { foreach (var one in Its) yield return one; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }");

        page.Errors.Select(error => error.Code).Should().Equal(refused ? ["EQ2021"] : [], string.Join("\n", page.Errors.Select(error => error.Message)));
    }

    /// <summary>What it holds besides its elements came from its own construction, which may have got it elsewhere.</summary>
    [Theory]
    [InlineData("new Shelf<Cart> { new Cart() }", "Carts.Worn()", true)]
    [InlineData("[new Cart()]", "Carts.Worn()", true)]
    [InlineData("new Shelf<Cart> { new Cart() }", "new Cart()", false)]
    [InlineData("[new Cart()]", "new Cart()", false)]
    public void AShelfMadeWithAnother_HoldsWhatItsConstructionGives(string made, string first, bool refused)
    {
        var page = Page("List<Cart>? _carts;", $"_carts = ((Shelf<Cart>)({made})).ToList();",
            "return new Text(string.Concat((_carts ?? []).Select(cart => cart.Said())));",
            "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public Cart See() { _seen++; return this; } public string Said() => Owner + _seen; } "
            + "public static class Carts { public static Cart Worn() => new Cart().See(); } "
            + $"public sealed class Shelf<T> : IEnumerable<T> {{ private readonly Cart _first = {first}; private readonly List<T> _its = new(); public void Add(T one) => _its.Add(one); "
            + "public IEnumerator<T> GetEnumerator() { yield return (T)(object)_first; foreach (var one in _its) yield return one; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }");

        page.Errors.Count(error => error.Code == "EQ2021").Should().Be(refused ? 1 : 0, string.Join("\n", page.Errors));
    }

    /// <summary>A method of the app's that makes a collection may put in it what it likes, whatever it is handed.</summary>
    [Theory]
    [InlineData("_carts = ((Shelf<Cart>)([new Cart()])).ToList();")]
    [InlineData("Shelf<Cart> all = [new Cart()]; _carts = all.ToList();")]
    public void AShelfABuilderMakes_HoldsWhatTheBuilderGives(string work)
    {
        var page = Page("List<Cart>? _carts;", work,
            "return new Text(string.Concat((_carts ?? []).Select(cart => cart.Said())));",
            "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public Cart See() { _seen++; return this; } public string Said() => Owner + _seen; } "
            + "public static class Shelves { public static Shelf<T> Of<T>(ReadOnlySpan<T> all) => new() { Its = { (T)(object)new Cart().See() } }; } "
            + "[System.Runtime.CompilerServices.CollectionBuilder(typeof(Shelves), \"Of\")] public sealed class Shelf<T> : IEnumerable<T> { public List<T> Its = new(); "
            + "public IEnumerator<T> GetEnumerator() { foreach (var one in Its) yield return one; } System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle(string.Join("\n", page.Errors.Select(error => error.Message)))
            .Which.Message.Should().Contain("a Cart keeps '_seen' to itself");
    }

    /// <summary>What an override works out is its answer wherever it is asked for, through the base too: the store below it is
    /// read by nobody, whether the wire carries the override or a <c>[JsonIgnore]</c> keeps it off.</summary>
    [Theory]
    [InlineData("")]
    [InlineData("[System.Text.Json.Serialization.JsonIgnore] ")]
    public void AStoreBelowAnAnswerWorkedOut_IsNoStateOfItsOwn(string attribute)
    {
        var page = Page("Memo? _memo; private static string Name(Doc doc) => doc.Title;", "_memo = new Memo { Sub = \"a\" }; _memo.Title = \"b\";",
            "return new Text(_memo is null ? \"none\" : Name(_memo) + _memo.Told());",
            "public class Doc { public virtual string Title { get; set; } = \"\"; } "
            + $"public sealed class Memo : Doc {{ public string Sub {{ get; set; }} = \"\"; {attribute}public override string Title => Sub + \"!\"; public string Told() => Title; }}");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_memo: { of: Memo, own: true, with: ");
    }

    /// <summary>
    /// What a constructor and a setter do make again: a field fed from a parameter that a getter alone shows, and what a
    /// setter works out from the value it takes, which the browser's setter does too. And the browser's own object keeps the
    /// rest: what the prefetch changes through a setter changes nothing its constructor fed.
    /// </summary>
    [Theory]
    [InlineData("Cart? _cart;", "_cart = new Cart(\"a\");",
        "public sealed class Cart(string name) { private readonly string _key = name.ToUpperInvariant(); public string Name { get; } = name; public string Said() => _key; }")]
    [InlineData("Cart _cart = new();", "_cart.Owner = \"a\";",
        "public sealed class Cart { private string _owner = \"\"; private string _upper = \"\"; public string Owner { get => _owner; set { _owner = value; _upper = value.ToUpperInvariant(); } } public string Said() => Owner + _upper; }")]
    [InlineData("Cart _cart = new(\"a\");", "_cart.Name = \"b\";",
        "public sealed class Cart(string name) { private readonly string _original = name; public string Name { get; set; } = name; public string Said() => _original + Name; }")]
    [InlineData("Cart _cart = new();", "_cart.Owner = \"a\";",
        "public sealed class Cart { private readonly Guid _key = Guid.NewGuid(); public string Owner { get; set; } = \"\"; public string Said() => Owner + _key.ToString().Length; }")]
    public void WhatTheBrowsersOwnObjectHolds_IsNotRefused(string field, string work, string type)
    {
        var page = Page(field, work, "return new Text(_cart?.Said() ?? \"none\");", type);

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain(field.Contains("new") ? "_cart: { same: { of: Cart, own: true, with: " : "_cart: { of: Cart, own: true, with: ");
    }

    /// <summary>
    /// An object made where it is given is as its construction leaves it, whatever its methods would do to one: a page's
    /// button counts from the zero both sides start at. One a local held first may have been worked on, and one whose
    /// constructor, or whose initializer's setter, counts is not the one the browser makes.
    /// </summary>
    [Theory]
    [InlineData("Cart? _cart;", "_cart = new Cart { Owner = \"a\" };", "", false)]
    [InlineData("List<Cart> _carts = []; private Cart? _cart => _carts[0];", "_carts.Add(new Cart());", "", false)]
    [InlineData("List<Cart> _carts = []; private Cart? _cart => _carts[0];", "_carts = new[] { \"a\", \"b\" }.Select(name => new Cart { Owner = name }).ToList();", "", false)]
    [InlineData("Shelf _shelf = new(); private Cart? _cart => _shelf.First;", "_shelf = new Shelf { First = _team == \"\" ? null : new Cart() };", "", false)]
    [InlineData("Cart? _cart;", "_cart = new Cart { Owner = \"a\" };", "public Cart() { See(); }", false)]
    [InlineData("Cart? _cart;", "_cart = new Cart { Owner = \"a\" }; _cart.See();", "", true)]
    [InlineData("Cart? _cart;", "var cart = new Cart(); cart.See(); _cart = cart;", "", true)]
    [InlineData("List<Cart> _carts = []; private Cart? _cart => _carts[0];", "_carts.AddRange(Cart.All());", "public static List<Cart> All() { var cart = new Cart(); cart.See(); return [cart]; }", true)]
    [InlineData("Cart? _cart;", "_cart = new Cart { Alias = \"a\" };", "public string Alias { get => Owner; set { Owner = value; _seen++; } }", true)]
    public void AnObjectMadeWhereItIsGiven_IsAsItsConstructionLeavesIt(string field, string work, string member, bool isRefused)
    {
        var page = Page(field, work, "return new Pressable(new Text(_cart?.Said() ?? \"none\"), () => SetState(() => _cart?.See()));",
            "public sealed class Shelf { public Cart? First { get; set; } } "
            + $"public sealed class Cart {{ private int _seen; public string Owner {{ get; set; }} = \"\"; public void See() => _seen++; public string Said() => Owner + _seen; {member} }}");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (isRefused) refused.Should().ContainSingle().Which.Message.Should().Contain("a Cart keeps '_seen' to itself");
        else page.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// What a setter marks besides the value it takes says that it ran, and the browser runs it where the value it is given
    /// is not the one its object holds: a page whose prefetch gave the value past the setter was marked, and one whose
    /// prefetch gave the setter the value there already was not.
    /// </summary>
    [Theory]
    [InlineData("_cart.Owner = \"a\";", "_dirty = true")]
    [InlineData("_cart.Rename(\"a\");", "_dirty = true")]
    [InlineData("_cart.Rename(\"a\");", "_dirty = value.Length > 0")]
    public void WhatASetterMarks_IsRefused(string work, string marks)
    {
        var page = Page("Cart _cart = new();", work, "return new Text(_cart.Said());",
            $"public sealed class Cart {{ private string _owner = \"\"; private bool _dirty; public string Owner {{ get => _owner; set {{ _owner = value; {marks}; }} }} public void Rename(string owner) => _owner = owner; public string Said() => Owner + _dirty; }}");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("a Cart keeps '_dirty' to itself");
    }

    /// <summary>A setter that gives a member what it starts with leaves it as the browser's object has it, whichever ran.</summary>
    [Fact]
    public void WhatASetterGivesBackToItsStart_IsNotRefused()
    {
        var page = Page("Cart _cart = new();", "_cart.Rename(\"a\");", "return new Text(_cart.Said());",
            "public sealed class Cart { private string _owner = \"\"; private int _page; public string Owner { get => _owner; set { _owner = value; _page = 0; } } public void Rename(string owner) => _owner = owner; public string Said() => Owner + _page; }");

        page.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// A class that captures a parameter of the name of a member its base has keeps it in a slot of its own, which is where
    /// the property that answers with it belongs: given to the base's name, the cart said its name twice.
    /// </summary>
    [Fact]
    public void AParameterOfTheNameOfABasesMember_IsGivenToItsOwnSlot()
    {
        var page = Page("Cart _cart = new(\"a\");", "_cart.Title = \"b\";", "return new Text(_cart.Said());",
            "public class Doc(string title) { public string Title { get; set; } = title; } public sealed class Cart(string title) : Doc(title) { public string Name => title; public string Said() => Name + Title; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("stores: { name: 'title$Cart' }");
    }

    /// <summary>A class whose only code the browser runs is an interface's default member is made on its twin, which has it.</summary>
    [Fact]
    public void ADefaultMemberTheBrowserCalls_IsTheClasssCode()
    {
        var page = Page("Cart _cart = new();", "_cart.Name = \"a\";", "return new Text(((IDescribed)_cart).Describe());",
            "public interface IDescribed { string Name { get; } string Describe() => \"x \" + Name; } public sealed class Cart : IDescribed { public string Name { get; set; } = \"\"; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_cart: { same: { of: Cart, own: true, with: [], members: {} } }");
    }

    /// <summary>
    /// A list, or an object, shown as an interface that says less than what its field holds loses the rest on the wire,
    /// where <c>System.Text.Json</c> writes the members of the type a member is declared as.
    /// </summary>
    [Theory]
    [InlineData("IReadOnlyList<ILine>", true)]
    [InlineData("IReadOnlyList<Line>", false)]
    [InlineData("IReadOnlyList<ICounted>", false)]
    [InlineData("IEnumerable<object>", false)]
    public void AFieldShownAsLessThanItHolds_IsRefused(string shown, bool isRefused)
    {
        var page = Page("Order _order = new();", "_order.Add(new Line { Name = \"tea\", Quantity = 2 });", "return new Text($\"{_order.Total()}\");",
            "public interface ILine { string Name { get; } } public interface ICounted : ILine { int Quantity { get; } } public sealed class Line : ICounted { public string Name { get; set; } = \"\"; public int Quantity { get; set; } } "
            + $"public sealed class Order {{ private readonly List<Line> _lines = []; public {shown} Lines => _lines; public void Add(Line line) => _lines.Add(line); public int Total() {{ var total = 0; foreach (var line in _lines) total += line.Quantity; return total; }} }}");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (isRefused) refused.Should().ContainSingle().Which.Message.Should().Contain("an Order keeps '_lines' to itself, and 'Total' reads it in the browser");
        else page.Errors.Should().BeEmpty();
    }

    /// <summary>A private auto-property is a field by another name: one a property answers with crosses by it.</summary>
    [Fact]
    public void APrivatePropertyAnotherShows_CrossesByIt()
    {
        var page = Page("Order _order = new();", "_order.Add(\"tea\");", "return new Text(_order.Said());",
            "public sealed class Order { private List<string> Lines { get; } = []; public IReadOnlyList<string> Items => Lines; public void Add(string line) => Lines.Add(line); public string Said() => string.Join(\"+\", Lines); }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("stores: { items: 'lines' }");
    }

    /// <summary>A view of the app's own by the name of one of .NET's says what its class makes it say, and not what the field holds.</summary>
    [Fact]
    public void AViewOfTheAppsOwn_DoesNotShowTheField()
    {
        var page = Page("Order _order = new();", "_order.Add(\"tea\");", "return new Text(_order.Said());",
            "public sealed class Lines { public List<string> All { get; } = []; public IReadOnlyList<string> AsReadOnly() => []; } "
            + "public sealed class Order { private readonly Lines _lines = new(); public IReadOnlyList<string> Items => _lines.AsReadOnly(); public void Add(string line) => _lines.All.Add(line); public string Said() => string.Join(\"+\", _lines.All); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("an Order keeps '_lines' to itself");
    }

    /// <summary>
    /// Each way the browser takes a base for one of the classes below it: a cast, <c>OfType</c> and <c>Cast</c>, a loop that
    /// names the type of its items, a <c>case</c> of a type's name, plain and qualified, and <c>GetType()</c>.
    /// </summary>
    [Theory]
    [InlineData("return new Text($\"{((Circle)_shapes[0]).R}\");")]
    [InlineData("return new Text($\"{_shapes.OfType<Circle>().Count()}\");")]
    [InlineData("return new Text($\"{_shapes.Cast<Circle>().First().R}\");")]
    [InlineData("var sum = 0d; foreach (Circle circle in _shapes) sum += circle.R; return new Text($\"{sum}\");")]
    [InlineData("switch (_shapes[0]) { case Circle: return new Text(\"round\"); default: return new Text(\"none\"); }")]
    [InlineData("switch (_shapes[0]) { case Drawn.Oval: return new Text(\"round\"); default: return new Text(\"none\"); }")]
    [InlineData("return new Text(_shapes[0].GetType().Name);")]
    [InlineData("return new Text(_shapes[0].Kind());")]
    public void ABaseTakenForAClassBelowIt_IsRefused(string build)
    {
        var page = Page("List<Shape> _shapes = [];", "_shapes.Add(new Circle());", build,
            "public class Shape { public string Name { get; set; } = \"\"; public string Kind() => GetType().Name; } public class Circle : Shape { public double R { get; set; } = 2; } public static class Drawn { public sealed class Oval : Circle { } }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("nothing sent says which Shape it is");
    }

    /// <summary>
    /// A computed property the browser reads is the answer that crossed until something changes it, and what changes it may
    /// be outside the object: a static the page sets, read by the property itself or by what it calls, the <c>Add</c> C# calls for an
    /// element among it, the time, the culture.
    /// </summary>
    [Theory]
    [InlineData("Quantity * Rates.Current", true)]
    [InlineData("Quantity * Rates.Of()", true)]
    [InlineData("Quantity * Rates.Odd(1)", true)]
    [InlineData("Quantity * Rates.Even(1)", true)]
    [InlineData("Quantity + DateTime.Now.Year", true)]
    [InlineData("Quantity + CultureInfo.CurrentCulture.Name.Length", true)]
    [InlineData("new Scale { Quantity }.N", true)]
    [InlineData("((Scale)([Quantity])).N", true)]
    [InlineData("Quantity * Rates.Fixed", false)]
    public void AComputedPropertyOfWhatIsOutside_IsTheClasssCode(string total, bool runs)
    {
        var page = Page("Line _line = new();", "_line.Quantity = 2;", "return new Text($\"{_line.Total}\");",
            $"public static class Rates {{ public const int Fixed = 2; public static int Current = 1; public static int Of() => Current; public static int Even(int n) => n == 0 ? Of() : Odd(n - 1); public static int Odd(int n) => n == 0 ? 1 : Even(n - 1); }} "
            + "public sealed class Scale : IEnumerable<int> { public int N; public void Add(int x) => N += x * Rates.Current; public IEnumerator<int> GetEnumerator() { yield return N; } "
            + "System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator(); } "
            + $"public sealed class Line {{ public int Quantity {{ get; set; }} public int Total => {total}; }}");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain(runs ? "_line: { same: { of: Line, own: true, " : "_line: { same: { members: {} } }");
    }

    /// <summary>A field <c>[JsonInclude]</c> writes is described as a property is: its long arrives as text otherwise.</summary>
    [Fact]
    public void AFieldTheWireCarries_IsDescribedToo()
    {
        var page = Page("Row? _row;", "_row = new Row(); _row.Id = 5;", "return new Text(_row?.Said() ?? \"none\");",
            "public sealed class Row { [JsonInclude] public long Id; public string Said() => $\"{Id + 1}\"; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_row: { of: Row, own: true, with: [], members: { id: 'long' } }");
    }

    /// <summary>
    /// A class whose computed property the browser reads runs its code: as the data the wire wrote, the total stayed the one
    /// the server drew when the page changed the quantity.
    /// </summary>
    [Fact]
    public void AComputedPropertyTheBrowserReads_IsTheClasssCode()
    {
        var page = Page("Order _order = new();", "_order.Price = 10m;", "_order.Quantity++; return new Text($\"{_order.Total}\");",
            "public sealed class Order { public int Quantity { get; set; } = 1; public decimal Price { get; set; } public decimal Total => Quantity * Price; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_order: { same: { of: Order, own: true, with: [], members: { price: 'decimal', total: 'decimal' } } }");
    }

    /// <summary>A class that holds its own kind is described by a spec that names itself, so each one below the first is made
    /// on its class too.</summary>
    [Fact]
    public void AClassThatHoldsItsOwnKind_IsMadeAllTheWayDown()
    {
        var page = Page("Comment? _thread;", "_thread = new Comment { Text = \"a\" };", "return new Text($\"{_thread?.Count()}\");",
            "public sealed class Comment { public string Text { get; set; } = \"\"; public List<Comment> Replies { get; set; } = []; public int Count() { var count = 1; foreach (var reply in Replies) count += reply.Count(); return count; } }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_thread: $eq.nestedSpec(($self) => ({ of: Comment, own: true, with: [], members: { replies: [$self] } }))");
    }

    /// <summary>
    /// One held as a class others derive from: the browser's own keeps its class, and one the prefetch puts in its place is
    /// refused where the browser asks which it is, unless the prefetch makes it as the class the member says.
    /// </summary>
    [Theory]
    [InlineData("Shape _shape = new Circle();", "_shape.Name = \"c\";", null)]
    [InlineData("Shape? _shape;", "_shape = new Shape { Name = \"c\" };", null)]
    [InlineData("Shape? _shape;", "_shape = new Circle { Name = \"c\" };", "nothing sent says which Shape it is, and 'Area' depends on it in the browser")]
    [InlineData("List<Shape> _shapes = []; private Shape _shape => _shapes[0];", "_shapes.Add(new Shape { Name = \"c\" });", null)]
    [InlineData("List<Shape> _shapes = []; private Shape _shape => _shapes[0];", "_shapes.Add(new Circle());", "nothing sent says which Shape it is, and 'Area' depends on it in the browser")]
    public void AValueOfADerivedClass_IsRefusedWhereTheBrowserAsksWhich(string field, string work, string? why)
    {
        var page = Page(field, work, "return new Text($\"{_shape?.Area()}\");",
            "public class Shape { public string Name { get; set; } = \"\"; public virtual double Area() => 0; } public sealed class Circle : Shape { public double R { get; set; } = 2; public override double Area() => 3 * R * R; }");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (why is null) refused.Should().BeEmpty();
        else refused.Should().ContainSingle().Which.Message.Should().Contain(why);
    }

    /// <summary>A collection of the app's own crosses as the list of its items, which has none of what its class declares.</summary>
    [Theory]
    [InlineData("_lines.Said()", true)]
    [InlineData("string.Join(\"+\", _lines)", false)]
    public void ACollectionOfTheAppsOwn_IsRefusedWhereTheBrowserCallsItsClass(string shown, bool isRefused)
    {
        var page = Page("Lines _lines = new();", "_lines.Add(\"a\");", $"return new Text({shown});",
            "public sealed class Lines : List<string> { public string Said() => string.Join(\"+\", this); }");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (isRefused) refused.Should().ContainSingle().Which.Message.Should().Contain("a Lines crosses as the list of its items");
        else refused.Should().BeEmpty();
    }

    /// <summary>A helper only the prefetch calls is the server's, so what it reads is no read of the browser's.</summary>
    [Fact]
    public void AHelperOnlyThePrefetchCalls_IsTheServers()
    {
        var page = Page("IRepo? _repo; private void Load() => _team = _repo!.Name();", "_repo = services.GetService(typeof(IRepo)) as IRepo; Load();",
            "return new Text(_team);", "public interface IRepo { string Name(); }");

        page.Errors.Should().BeEmpty();
    }

    /// <summary>
    /// A page handed on whole to code the build does not read: what its object shows crosses, and the build warns of what
    /// the browser reads besides, on the member, since nothing says whether that code worked on it.
    /// </summary>
    [Theory]
    [InlineData("Cart Cart { get; } = new();", "public", true)]
    [InlineData("Cart Cart { get; } = new();", "private", false)]
    public void APageHandedToCodeThatIsNotRead_IsWarnedOf(string member, string access, bool isWarned)
    {
        var page = Page($"ILoader? _loader; {access} {member}", "_loader?.Fill(this);", "return new Text(Cart.Said());",
            "public interface ILoader { void Fill(object page); } public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public string Said() => Owner + _seen; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain(isWarned ? "cart: { of: Cart, own: true, with: [], members: {} }" : "cart: { same: { of: Cart, own: true, with: [], members: {} } }");
        var warned = page.Warnings.Where(warning => warning.Code == "EQ2021").Select(warning => warning.Message).ToList();
        if (isWarned) warned.Should().ContainSingle().Which.Should().Contain("'Cart'").And.Contain("'_seen'");
        else warned.Should().BeEmpty();
    }

    /// <summary>One given by taking a tuple apart is given, as by an assignment of its own.</summary>
    [Fact]
    public void AValueATupleGives_IsGiven()
    {
        var page = Page("IPrice? _price;", "(_price, _team) = (new Price(), \"x\");", "return new Text(_price?.Said() ?? \"none\");",
            "public interface IPrice { string Said(); } public sealed class Price : IPrice { public string Said() => \"p\"; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("nothing sent says which IPrice it is");
    }

    /// <summary>
    /// What a Server Action answers with is made on its class where the page calls it, and refused where the browser reads
    /// what the class keeps to itself.
    /// </summary>
    [Theory]
    [InlineData("=> Task.FromResult(new Cart());", "public string Said() => Owner;", null)]
    [InlineData("=> Task.FromResult(new Cart());", "private int _seen; public void See() => _seen++; public string Said() => Owner + _seen;", null)]
    [InlineData("{ var cart = new Cart(); cart.See(); return Task.FromResult(cart); }", "private int _seen; public void See() => _seen++; public string Said() => Owner + _seen;",
        "a Cart keeps '_seen' to itself, and 'Said' reads it in the browser")]
    public void WhatAServerActionAnswersWith_IsMadeOnItsClass(string body, string members, string? why)
    {
        var page = Page("async void Show() { var cart = await Load(); SetState(() => _team = cart.Said()); } [ServerAction] public Task<Cart> Load() " + body,
            "_team = \"a\";", "return new Pressable(new Text(_team), Show);",
            $"public sealed class Cart {{ public string Owner {{ get; set; }} = \"\"; {members} }}");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (why is null)
        {
            page.Errors.Should().BeEmpty();
            page.TypeScript.Should().Contain("{ of: Cart, own: true, with: [], members: {} })");
        }
        else refused.Should().ContainSingle().Which.Message.Should().Contain("'Load' answers with what the browser cannot make again").And.Contain(why);
    }

    /// <summary>
    /// A local given itself over and over names the object it named: the list of what it names doubled at each assignment,
    /// so thirty lines of <c>query = query.With(…)</c> took a compile's memory.
    /// </summary>
    [Fact]
    public void ALocalGivenItselfOverAndOver_IsReadOnce()
    {
        var few = Allocated(4);
        var many = Allocated(24);

        many.Should().BeLessThan(few * 4, "twenty more lines are twenty more reads");

        static long Allocated(int times)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var page = Page("Query _query = new();", "var query = _query; " + string.Concat(Enumerable.Repeat("query = query.With(\"a\"); ", times)) + "_team = query.Said();",
                "return new Text(_query.Said());",
                "public sealed class Query { public string Text { get; set; } = \"\"; public Query With(string text) => new() { Text = Text + text }; public string Said() => Text; }");
            page.Errors.Should().BeEmpty();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }

    /// <summary>
    /// What is not refused: a private field the browser's code never reads (an aggregate's version for its repository), an
    /// event nobody subscribed to on the server, a cache made again when it is missing, and a lock.
    /// </summary>
    [Theory]
    [InlineData("public sealed class Cart { private int _version; public string Owner { get; set; } = \"\"; public void Save() => _version++; public string Said() => Owner; }",
        "_cart = new Cart { Owner = \"a\" }; _cart.Save();")]
    [InlineData("public sealed class Cart { public event Action? Changed; public string Owner { get; set; } = \"\"; public string Said() { Changed?.Invoke(); return Owner; } }",
        "_cart = new Cart { Owner = \"a\" };")]
    [InlineData("public sealed class Cart { private string? _upper; public string Owner { get; set; } = \"\"; public string Said() => _upper ??= Owner.ToUpperInvariant(); }",
        "_cart = new Cart { Owner = \"a\" };")]
    [InlineData("public sealed class Cart { private readonly object _gate = new(); public string Owner { get; set; } = \"\"; public string Said() { lock (_gate) return Owner; } }",
        "_cart = new Cart { Owner = \"a\" };")]
    public void AClassWhoseBrowserCodeMissesNothing_IsNotRefused(string type, string work)
    {
        var page = Page("Cart? _cart;", work, "return new Text(_cart?.Said() ?? \"none\");", type);

        page.Errors.Where(error => error.Code == "EQ2021").Should().BeEmpty();
        page.TypeScript.Should().Contain("_cart: { of: Cart, own: true, with: []");
    }

    /// <summary>
    /// The value is built as System.Text.Json builds it: by the constructor its members fill, its other members given to
    /// it, and one that answers with a private field given to the field.
    /// </summary>
    [Theory]
    [InlineData("public sealed class Cart { private readonly List<string> _lines = new(); public IReadOnlyList<string> Lines => _lines; public void Add(string line) => _lines.Add(line); public string Said() => string.Join(\"+\", _lines); }",
        "_cart = new Cart(); _cart.Add(\"a\");", "{ of: Cart, own: true, with: [], members: {}, stores: { lines: '_lines' } }")]
    [InlineData("public sealed class Cart(string owner, long total) { public string Owner { get; } = owner; public long Total { get; } = total; public string Said() => Owner + Total; }",
        "_cart = new Cart(\"a\", 2);", "{ of: Cart, own: true, with: ['owner', 'total'], members: { total: 'long' } }")]
    public void AClassThatShowsAllItKeeps_IsBuiltByItsConstructor(string type, string work, string spec)
    {
        var page = Page("Cart? _cart;", work, "return new Text(_cart?.Said() ?? \"none\");", type);

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_cart: " + spec);
    }

    /// <summary>One the page only reads the members of is the data the wire wrote, and its class reaches no module.</summary>
    [Fact]
    public void AClassThePageOnlyReads_IsData()
    {
        var page = Page("Cart? _cart;", "_cart = new Cart { Total = 2 };", "return new Text(_cart?.Owner ?? \"none\");",
            "public sealed class Cart { private int _version; public string Owner { get; set; } = \"\"; public long Total { get; set; } public void Save() => _version++; }");

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_cart: { members: { total: 'long' } }").And.NotContain("import { Cart }");
    }

    /// <summary>
    /// The wire names no class. A member of an interface's type never crosses, since the browser resolves a service for
    /// itself, so one the prefetch gives a value would be empty where the browser reads it. In a list of them the items
    /// cross as data, which has no code to call.
    /// </summary>
    [Theory]
    [InlineData("ICart? _cart;", "_cart = new Cart();", "_cart?.Said() ?? \"none\"", "nothing sent says which ICart it is")]
    [InlineData("ICart? _cart;", "_cart = new Cart();", "_cart?.Owner ?? \"none\"", "nothing sent says which ICart it is")]
    [InlineData("ICart? _cart;", "_cart = new Cart(); _team = _cart.Said();", "_team", null)]
    [InlineData("List<ICart> _carts = [];", "_carts = [new Cart()];", "_carts[0].Said()", "nothing sent says which ICart it is, and the browser calls it")]
    [InlineData("List<ICart> _carts = [];", "_carts = [new Cart()];", "_carts[0].Owner", null)]
    public void AnInterfaceTheBrowserNeeds_IsRefused(string field, string work, string shown, string? why)
    {
        var page = Page(field, work, $"return new Text({shown});",
            "public interface ICart { string Owner { get; } string Said(); } public sealed class Cart : ICart { public string Owner { get; set; } = \"\"; public string Said() => Owner; }");

        var refused = page.Errors.Where(error => error.Code == "EQ2021").ToList();
        if (why is null) refused.Should().BeEmpty();
        else refused.Should().ContainSingle().Which.Message.Should().Contain(why);
    }

    /// <summary>A service the page is handed is the browser's own there, so a prefetch may call it for its effect.</summary>
    [Fact]
    public void AServiceThePrefetchCalls_IsNotRefused()
    {
        var page = Page("IAudit? _audit;", "_audit?.Seen();", "_audit?.Seen(); return new Text(_team);", "public interface IAudit { void Seen(); }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().BeEmpty();
    }
}
