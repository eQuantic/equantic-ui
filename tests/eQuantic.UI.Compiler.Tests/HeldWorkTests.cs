using System;
using System.Linq;
using System.Text;
using FluentAssertions;
using Xunit;
using static eQuantic.UI.Compiler.Tests.HeldPage;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// Where the build looks for what the server put in an object a page holds, and for what the browser reads of it (#2922):
/// wherever the prefetch's code goes, through each class the value may be, and as the component's own constructor left it.
/// </summary>
public class HeldWorkTests
{
    private const string Cart = "public sealed class Cart { private int _seen; public string Owner { get; set; } = \"\"; public void See() => _seen++; public int Next() => ++_seen; public string Said() => Owner + _seen; }";

    /// <summary>Work on the items of a list a member holds is work on the member's objects: by a lambda, by a query, by a loop
    /// over a copy of the list, and by the answer a call takes from each.</summary>
    [Theory]
    [InlineData("_carts.ForEach(cart => cart.See());")]
    [InlineData("var open = _carts.Where(cart => cart.Owner != \"\").ToList(); foreach (var cart in open) cart.See();")]
    [InlineData("var open = _carts.ToArray(); open[0].See();")]
    [InlineData("_team = string.Join(\",\", _carts.Select(cart => cart.Next()).ToList());")]
    [InlineData("_team = _carts.Sum(cart => cart.Next()) + \"\";")]
    [InlineData("_team = (from cart in _carts select cart.Next()).Count() + \"\";")]
    [InlineData("_carts.OrderBy(cart => cart.Owner).ToList().ForEach(cart => { var one = cart; one.See(); });")]
    public void WorkOnTheItemsOfAList_IsReadToo(string work)
    {
        var page = Page("List<Cart> _carts = [new()];", work, "return new Text(_carts[0].Said());", Cart);

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_carts'").And.Contain("'_seen'");
    }

    /// <summary>A copy of the list is the prefetch's own: what is added to it, or taken from it, is no work on the member.</summary>
    [Theory]
    [InlineData("var open = _carts.Where(cart => cart.Owner != \"\").ToList(); open.Clear(); _team = open.Count + \"\";")]
    [InlineData("var open = _carts.ToList(); open.RemoveAt(0); open.Reverse();")]
    [InlineData("var names = _carts.Select(cart => cart.Owner).ToList(); names.Add(\"b\"); _team = names[0];")]
    public void WorkOnACopyOfAList_IsNoWorkOnTheMember(string work)
    {
        var page = Page("List<Cart> _carts = [new()];", work, "return new Text(_carts[0].Said());", Cart);

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("_carts: { same: ");
    }

    /// <summary>What the browser runs is followed through each class that answers a call: an implementation of an interface, an
    /// override of a base the source declares, however the browser came to hold one.</summary>
    [Theory]
    [InlineData("IRule _rule = new Vip(); private Cart _cart = new();", "return new Text(_rule.Price(_cart));",
        "public interface IRule { string Price(Cart cart); } public sealed class Vip : IRule { public string Price(Cart cart) => cart.Said(); }")]
    [InlineData("Rule _rule = new Vip(); private Cart _cart = new();", "return new Text(_rule.Price(_cart));",
        "public abstract class Rule { public string Price(Cart cart) => Told(cart); protected abstract string Told(Cart cart); } public sealed class Vip : Rule { protected override string Told(Cart cart) => cart.Said(); }")]
    [InlineData("Cart _cart = new();", "return new Shown(_cart);",
        "public abstract class Card : StatelessComponent { public override VisualNode Build(ComponentContext context) => Body(); protected abstract VisualNode Body(); } public sealed class Shown(Cart cart) : Card { protected override VisualNode Body() => new Text(cart.Said()); }")]
    public void CodeAnImplementationOrAnOverrideRuns_IsTheBrowsersToo(string members, string build, string types)
    {
        var page = Page(members, "_cart.See();", build, Cart + " " + types);

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_cart'").And.Contain("'_seen'");
    }

    /// <summary>What .NET's own methods ask of an <c>object</c> they take, its text or whether it equals another, is the class's code.</summary>
    [Theory]
    [InlineData("return new Text(string.Format(\"{0}\", _cart));")]
    [InlineData("return new Text(string.Concat(\"a\", _cart));")]
    [InlineData("return new Text(new System.Text.StringBuilder().Append(_cart).ToString());")]
    [InlineData("return new Text(Convert.ToString(_cart) ?? \"\");")]
    [InlineData("return new Text(object.Equals(_cart, null) ? \"a\" : \"b\");")]
    public void WhatDotNetAsksOfAnObject_IsTheClasssCode(string build)
    {
        var page = Page("Cart _cart = new();", "_cart.See();", build,
            "public sealed class Cart { private int _seen; public void See() => _seen++; public override string ToString() => _seen + \"\"; public override bool Equals(object? other) => other is Cart && _seen > 0; public override int GetHashCode() => _seen; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_seen'");
    }

    /// <summary>What a class below the one a member is declared as keeps to itself is the object's too.</summary>
    [Theory]
    [InlineData("Shape _held = new Circle();", "if (_held is Circle circle) circle.Grow();", "return new Text(_held.Area() + \"\");")]
    [InlineData("List<Shape> _held = [new Circle()];", "foreach (var circle in _held.OfType<Circle>()) circle.Grow();", "return new Text(_held[0].Area() + \"\");")]
    [InlineData("List<Shape> _held = [new Circle()];", "((Circle)_held[0]).Wide = 3;", "return new Text(_held[0].Area() + \"\");")]
    public void WhatAClassBelowKeeps_IsAskedOfAMemberDeclaredAsItsBase(string field, string work, string build)
    {
        var page = Page(field, work, build,
            "public class Shape { public virtual int Area() => 0; } public sealed class Circle : Shape { private int _round = 2; public int Wide { get; set; } = 1; public void Grow() => _round++; public override int Area() => Wide * _round * _round; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_held'");
    }

    /// <summary>An object the browser's own constructor worked on is not the one the prefetch made in its place, nor the one it
    /// moved there: what the constructor left in it is not what the server's holds.</summary>
    [Theory]
    [InlineData("Cart _cart = new(); public Held() => _cart.See();", "_cart = new Cart { Owner = \"a\" };", "_cart.Said()")]
    [InlineData("Cart _cart = null!; public Held() => Reset(); private void Reset() { _cart = new Cart(); _cart.See(); }", "_cart = new Cart { Owner = \"a\" };", "_cart.Said()")]
    [InlineData("List<Cart> _carts = [new(), new()]; public Held() => _carts[0].See();", "_carts.RemoveAt(0);", "_carts[0].Said()")]
    [InlineData("List<Cart> _carts = [new(), new()]; public Held() => _carts[0].See();", "_carts.Reverse();", "_carts[0].Said()")]
    public void WhatTheConstructorDidToAnObject_IsNotWhatItsReplacementHolds(string members, string work, string said)
    {
        var page = Page(members, work, $"return new Text({said});", Cart);

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_seen'");
    }

    /// <summary>A member a method of the constructor's fills starts with what that method gives it, as one it assigns itself does.</summary>
    [Fact]
    public void AMemberAMethodOfTheConstructorsFills_DoesNotStartBare()
    {
        var page = Page("Cart _cart = null!; public Held() => Reset(); private void Reset() => _cart = new Cart(\"k\");", "_cart = new Cart(\"s\");", "return new Text(_cart.Said());",
            "public sealed class Cart(string key) { private readonly string _upper = key.ToUpperInvariant(); public string Key { get; } = key; public string Said() => _upper; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_upper'");
    }

    /// <summary>A setter gives a field its value again only where it always does: not under a condition, nor after a way out.</summary>
    [Theory]
    [InlineData("_owner = value; if (value.Length > _longest.Length) _longest = value;")]
    [InlineData("if (value.Length <= _longest.Length) { _owner = value; return; } _owner = value; _longest = value;")]
    [InlineData("_owner = value; for (var i = _longest.Length; i < value.Length; i++) _longest = value;")]
    [InlineData("_owner = value; _ = value.Length > _longest.Length && (_longest = value) != \"\";")]
    public void ASetterThatAssignsUnderACondition_IsRefused(string setter)
    {
        var page = Page("Cart _cart = new();", "_cart.Owner = \"abcdef\"; _cart.Owner = \"ab\";", "return new Text(_cart.Said());",
            $"public sealed class Cart {{ private string _owner = \"\"; private string _longest = \"\"; public string Owner {{ get => _owner; set {{ {setter} }} }} public string Said() => _longest; }}");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_longest'");
    }

    /// <summary>A generic class is asked as any other is.</summary>
    [Fact]
    public void ASetterOfAGenericClassThatMarksTheObject_IsRefused()
    {
        var page = Page("Cart<string> _cart = new();", "_cart.Rename(\"a\");", "return new Text(_cart.Said());",
            "public sealed class Cart<T> { private T? _owner; private bool _dirty; public T? Owner { get => _owner; set { _owner = value; _dirty = true; } } public void Rename(T owner) => _owner = owner; public string Said() => $\"{_owner} {_dirty}\"; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_dirty'");
    }

    /// <summary>What a class starts with varies where the code its start calls does, and where it counts.</summary>
    [Theory]
    [InlineData("private readonly string _key = Keys.New();")]
    [InlineData("private readonly string _key = Keys.Of(\"a\");")]
    [InlineData("private readonly int _key = Keys.Count++;")]
    [InlineData("private readonly int _key = ++_made; private static int _made;")]
    [InlineData("private readonly int _key; private static int _made; public Cart() => _key = Take(); private static int Take() => ++_made;")]
    public void AStartThatVariesThroughACall_IsRefused(string key)
    {
        var page = Page("Cart? _cart;", "_cart = new Cart();", "return new Text(_cart?.Said() ?? \"none\");",
            "public static class Keys { public static int Count; public static string New() => Guid.NewGuid().ToString(); public static string Of(string name) => name + New(); } "
            + $"public sealed class Cart {{ {key} public string Said() => $\"{{_key}}\"; }}");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_key'");
    }

    /// <summary>An <c>object</c> a class is given is what it holds, and one it makes for a lock is not.</summary>
    [Fact]
    public void AnObjectAClassIsGiven_IsNoLock()
    {
        var page = Page("Cart? _cart;", "_cart = new Cart(7);", "return new Text(_cart?.Said() ?? \"none\");",
            "public sealed class Cart(object key) { private readonly object _key = key; public string Said() => $\"{_key}\"; }");

        page.Errors.Where(error => error.Code == "EQ2021").Should().ContainSingle().Which.Message.Should().Contain("'_key'");
    }

    /// <summary>Of an object made where it is given, a member code outside the class could change is as its construction left it.</summary>
    [Theory]
    [InlineData("internal int Page { get; set; } = 1;", "_cart = new Cart { Owner = \"a\" };", false)]
    [InlineData("protected int Page = 1;", "_cart = new Cart { Owner = \"a\" };", false)]
    [InlineData("internal int Page { get; set; } = 1;", "_cart = new Cart { Owner = \"a\", Page = 3 };", true)]
    [InlineData("internal int Page { get; set; } = 1;", "_cart = new Cart { Owner = \"a\" }; _cart.Page = 3;", true)]
    public void AMemberThatIsNotPrivate_IsAsTheConstructionLeftIt(string member, string work, bool isRefused)
    {
        var page = Page("Cart? _cart;", work, "return new Text(_cart?.Said() ?? \"none\");",
            $"public class Cart {{ public string Owner {{ get; set; }} = \"\"; {member} public string Said() => Owner + Page; }}");

        page.Errors.Any(error => error.Code == "EQ2021").Should().Be(isRefused);
    }

    /// <summary>
    /// An object only code both sides run gives the member is the browser's own to make, so the map leaves it out: the
    /// payload is read off the page that drew, and what crossed kept <c>??=</c> from ever making it.
    /// </summary>
    [Theory]
    [InlineData("if (_team != \"\") _cart ??= CartOf(_team); return new Text(_cart?.Said() ?? \"none\");", "")]
    [InlineData("Make(); return new Text(_cart?.Said() ?? \"none\");", "private void Make() { if (_team != \"\") _cart ??= CartOf(_team); }")]
    public void AnObjectBuildMakes_IsNotTakenFromTheServer(string build, string helper)
    {
        var page = Page("Cart? _cart; private static Cart CartOf(string owner) { var cart = new Cart { Owner = owner }; cart.See(); return cart; } " + helper,
            "_team = \"core\";", build, Cart);

        page.Errors.Should().BeEmpty();
        page.TypeScript.Should().Contain("return { _team: 'declared' };");
    }

    /// <summary>
    /// A package's code handed the page may call what the page shows, and through it change what the page keeps to itself, so
    /// that is said too. What only the page's own code does is not.
    /// </summary>
    [Theory]
    [InlineData("public void Visit() => _cart.See();", true)]
    [InlineData("public void Visit() => Count(); private void Count() => _cart.See();", true)]
    [InlineData("private void Visit() => _cart.See();", false)]
    [InlineData("public string Visit() => _cart.Said();", false)]
    public void APrivateMemberAMethodInReachWorksOn_IsWarnedOf(string method, bool isWarned)
    {
        var page = Page("Cart _cart = new(); " + method, "GC.KeepAlive(this);", "return new Text(_cart.Said());", Cart);

        page.Errors.Should().BeEmpty();
        page.Warnings.Any(warning => warning.Code == "EQ2021" && warning.Message.Contains("'_seen'")).Should().Be(isWarned);
    }

    /// <summary>
    /// A field worked out from a parameter comes back where the wire gives the parameter back: a property only the class
    /// sets does, and one an initializer may set after the constructor does not.
    /// </summary>
    [Theory]
    [InlineData("public string Owner { get; } = owner;", "", false)]
    [InlineData("public string Owner { get; private set; } = owner;", "", false)]
    [InlineData("public string Owner { get; private set; } = owner; public void Name(string name) => Owner = name;", "", false)]
    [InlineData("public string Owner { get; private set; } = owner; public void Name(string name) => Owner = name;", "_cart.Name(\"bob\");", true)]
    [InlineData("private string _owner = owner; public string Owner => _owner; public void Name(string name) => _owner = name;", "", false)]
    [InlineData("private string _owner = owner; public string Owner => _owner; public void Name(string name) => _owner = name;", "_cart.Name(\"bob\");", true)]
    [InlineData("public string Owner { get; init; } = owner;", "", true)]
    public void AFieldWorkedOutFromAParameterTheWireGivesBack_IsMadeAgain(string owner, string then, bool isRefused)
    {
        var page = Page("Cart? _cart;", "_cart = new Cart(\"ada\"); " + then, "return new Text(_cart?.Said() ?? \"\");",
            "public sealed class Cart(string owner) { private readonly string _short = owner.Substring(0, 1); " + owner + " public string Said() => _short; }");

        page.Errors.Any(error => error.Code == "EQ2021").Should().Be(isRefused);
    }

    /// <summary>
    /// Classes that refer to each other both ways, as a domain's do, are each described once. Written at every place it is
    /// reached, the map held a description of each path through them.
    /// </summary>
    [Fact]
    public void ClassesThatReferToEachOther_AreEachDescribedOnce()
    {
        string[] names = ["Customer", "Order", "Line", "Product", "Supplier", "Invoice", "Payment"];
        var types = new StringBuilder();
        foreach (var name in names)
            types.Append($"public sealed class {name} {{ public long Id {{ get; set; }} public string Said() => \"{name}\" + Id; ")
                .Append(string.Concat(names.Where(other => other != name).Select(other => $"public {other}? {other} {{ get; set; }} "))).Append("} ");
        var said = string.Join(" + ", names.Skip(1).Select(name => $"_held.{name}?.Said()"));

        var page = Page("Customer _held = new();", "_held.Id = 3;", $"return new Text(_held.Said() + {said});", types.ToString());

        page.Errors.Should().BeEmpty();
        foreach (var name in names)
            page.TypeScript.Split($"of: {name},").Should().HaveCount(2, $"{name} is described once");
    }
}
