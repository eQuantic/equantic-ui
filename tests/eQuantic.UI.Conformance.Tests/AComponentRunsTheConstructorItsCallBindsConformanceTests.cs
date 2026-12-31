using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A component with several constructors runs, in the browser, the one C# binds (#2897). Its twin had one, the widest's, and every
/// <c>new</c> ran it, whichever the page called: a component built by a narrower one had the widest's defaults, and the page changed
/// what the server drew as it hydrated. The call names the constructor now, wherever it is written: a page, a list, a base's call and
/// a chain.
/// </summary>
public class AComponentRunsTheConstructorItsCallBindsConformanceTests
{
    private const string Source = """
        using System.Linq;
        using eQuantic.UI.Primitives;
        using eQuantic.UI.Web;
        public abstract class Drawn : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) => new Text("d", TypeRole.BodyM);
        }
        public sealed class Card : StatelessComponent
        {
            public string Say = "start";
            public string Tone { get; set; } = "plain";
            public Card() { Say += "none"; }
            public Card(string text) { Say += text; }
            public override VisualNode Build(ComponentContext context) => new Text(Say, TypeRole.BodyM);
        }
        public sealed class Two : Drawn
        {
            public string Say;
            public Two(string text) { Say = text; }
            public Two(int a, int b) { Say = (a + b).ToString(); }
        }
        public sealed class Alike : Drawn
        {
            public string Say;
            public Alike(string text) { Say = "text " + text; }
            public Alike(int count) { Say = "count " + count; }
            public Alike(string[] all) => Say = "all " + all.Length;
            public Alike(int? maybe, bool sure = true) { Say = "maybe " + (maybe ?? -1) + sure; }
        }
        public sealed class Chained : Drawn
        {
            public string Say = "";
            public int Size { get; } = 1;
            public Chained(string text, int size) { Say += text + size; Size = size; }
            public Chained(string text) : this(text + "!", 7) { Say += "one"; }
            public Chained() : this("none") { Say += "zero"; }
        }
        public sealed class Primary(string title) : Drawn
        {
            private readonly string _heading = title.ToUpperInvariant();
            public Primary() : this("untitled") { Extra = "e"; }
            public Primary(int n, string prefix = "n") : this(prefix + n) { }
            public string Extra { get; } = "";
            public string Say() => title + "|" + _heading + "|" + Extra;
        }
        public sealed class Bare() : Drawn
        {
            public string Say = "bare";
            public Bare(string text) : this() { Say += text; }
        }
        public abstract class Titled : Drawn
        {
            public string Title;
            protected Titled() { Title = "none"; }
            protected Titled(string title) { Title = title; }
            protected Titled(int first, int second) { Title = first + "/" + second; }
        }
        public sealed class NoCall : Titled { }
        public sealed class Implied : Titled { public string Own = "o"; public Implied(string own) { Own = own + Title; } }
        public sealed class ByText : Titled { public ByText(string t) : base(t + "?") { } }
        public sealed class ByNamed(int a) : Titled(second: a, first: a + 1);
        public sealed class Early : Drawn
        {
            public string Say = "early";
            public string Tone { get; set; } = "plain";
            public Early(string text) { if (text == "") return; Say = text; }
        }
        public sealed class Hidden : Drawn
        {
            public string Say;
            private Hidden(string a, string b, string c) { Say = a + b + c; }
            public Hidden(string a) : this(a, "-", a) { }
            public static Hidden Of(string a) => new(a, "+", a);
        }
        public sealed class Counted : Drawn
        {
            public static int Runs;
            private int _n = ++Runs;
            public int Twice { get; } = Runs * 2;
            public Counted() { }
            public Counted(int by) { _n += by; }
            public string Say() => _n + "|" + Twice;
        }
        public sealed class Panel : HtmlElement
        {
            private readonly string _text;
            public Panel() { _text = "none"; }
            public Panel(string text) { _text = text; }
            public Panel(int a, int b) : this(a + "," + b) { }
            public string Says() => _text;
            public override HtmlNode Render() { return new HtmlNode { Tag = "p" }; }
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("the narrow one and the widest", "return new Card().Say + \"/\" + new Card(\"x\").Say;"),
        ("the narrow one with an initializer and a key", "var c = new Card { Tone = \"t\", Key = \"k\" }; return c.Say + c.Tone + c.Key;"),
        ("the narrow one, target-typed", "Card c = new() { Tone = \"t\" }; Card d = new(); Card e = new(\"y\"); return c.Say + c.Tone + d.Say + d.Tone + e.Say;"),
        ("two that share no parameter", "return new Two(\"x\").Say + \"/\" + new Two(1, 2).Say;"),
        ("several that take as many", "return new Alike(\"t\").Say + \"/\" + new Alike(3).Say + \"/\" + new Alike(new[] { \"a\", \"b\" }).Say + \"/\" + new Alike((int?)null).Say + \"/\" + new Alike(4, false).Say;"),
        ("a chain of three", "return new Chained().Say + new Chained().Size + \"/\" + new Chained(\"a\").Say + \"/\" + new Chained(\"a\", 2).Say;"),
        ("a primary one and two that chain to it", "return new Primary(\"p\").Say() + \"/\" + new Primary().Say() + \"/\" + new Primary(4).Say() + \"/\" + new Primary(prefix: \"m\", n: 5).Say();"),
        ("a primary one that takes nothing", "return new Bare().Say + \"/\" + new Bare(\"x\").Say;"),
        ("a base's, called by nobody, by the constructor's own and by each written call",
            "return new NoCall().Title + \"/\" + new Implied(\"i\").Own + \"/\" + new ByText(\"t\").Title + \"/\" + new ByNamed(3).Title;"),
        ("a body that returns early leaves the initializer its turn", "var a = new Early(\"\") { Tone = \"t\" }; var b = new Early(\"x\") { Tone = \"u\" }; return a.Say + a.Tone + b.Say + b.Tone;"),
        ("one only the component calls", "return new Hidden(\"a\").Say + \"/\" + Hidden.Of(\"b\").Say;"),
        ("each initializer runs once, in its order", "Counted.Runs = 0; return new Counted().Say() + \"/\" + new Counted(5).Say() + \"/\" + Counted.Runs;"),
        ("a list of them", "var all = new System.Collections.Generic.List<Card> { new(), new(\"a\"), new() { Tone = \"t\" } }; return string.Join(\",\", all.Select(c => c.Say + c.Tone));"),
        ("an HtmlElement's", "return new Panel().Says() + \"/\" + new Panel(\"x\").Says() + \"/\" + new Panel(1, 2).Says() + \"/\" + new Panel(\"i\") { Id = \"d\" }.Id;"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AComponent_RunsTheConstructorItsCallBinds(bool typeAnnotations) => ModuleGraph.AssertSameAsDotNet(Source, typeAnnotations, Cases);
}
