using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a component holds for a service its constructor takes, read on both sides: what its caller handed it, an object or
/// <c>null</c>, written or left to the parameter's default. The twin asked the container whatever the call wrote, so a
/// service of the caller's own was dropped in the browser (#2868) and a component handed <c>null</c> drew with the one the
/// app registers (#3041). The container's is what a page it builds is handed, and what the factory the SDK writes asks for.
/// </summary>
public class AServiceAComponentIsPassedConformanceTests
{
    private const string Components = """
        public interface IMark { string Of(string text); }
        public sealed class Stars : IMark { public string Of(string text) => "*" + text; }
        public sealed class Dots(int count = 1) : IMark { public string Of(string text) => new string('.', count) + text; }
        public interface IInk { string Name { get; } }
        public sealed class Blue : IInk { public string Name => "blue"; }

        public sealed class Row(IMark? mark, string text, int size = 1) : StatelessComponent
        {
            public string Tone { get; init; } = "plain";
            public string Says() => (mark is null ? "none" : mark.Of(text)) + "|" + size + "|" + Tone;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Mixed : StatelessComponent
        {
            private readonly IMark? _mark;
            private readonly IInk? _ink;
            public Mixed(string text, IMark? mark = null, int size = 2, IInk? ink = null) { Text = text; _mark = mark; Size = size; _ink = ink; }
            public string Text { get; }
            public int Size { get; }
            public string Tone { get; init; } = "plain";
            public string Says() => (_mark is null ? "none" : _mark.Of(Text)) + "|" + Size + "|" + (_ink is null ? "no ink" : _ink.Name) + "|" + Tone;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Alone(IMark? mark = null) : StatelessComponent
        {
            public string Says() => mark is null ? "none" : mark.Of("alone");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Many(IMark? mark = null, params string[] rest) : StatelessComponent
        {
            public string Says() => (mark is null ? "none" : mark.Of("m")) + "|" + rest.Length + string.Join(",", rest);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Cell<T>(T item, IMark? mark = null) : StatelessComponent where T : class
        {
            public string Says() => (item is IMark own ? own.Of("cell") : "no mark") + "|" + (mark is null ? "none" : mark.Of("c"));
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Outer(IMark? mark) : StatelessComponent
        {
            public string Says() => new Row(mark, "inner").Says();
            public override VisualNode Build(ComponentContext context) => new Row(mark, "inner");
        }

        public sealed class Replaces(IMark? mark) : StatelessComponent
        {
            public IMark? Other { get; set; }
            public string Says() { mark = Other; return new Row(mark, "replaced").Says(); }
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public abstract class Titled(string title, IMark? mark = null, int size = 3) : StatelessComponent
        {
            public string Says() => (mark is null ? "none" : mark.Of(title)) + "|" + size;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class HandsNull() : Titled("null", null);
        public sealed class HandsItsOwn(IMark? mark) : Titled("own", mark, 4);
        public sealed class HandsAnother() : Titled(size: 5, mark: new Dots(2), title: "another");
        public sealed class LeavesItOut(string title) : Titled(title);
        public sealed class LeavesItOutBefore : Titled { public LeavesItOutBefore() : base("before", size: 6) { } }

        public sealed class Owner : StatelessComponent
        {
            public IMark? Mark { get; init; }
            public override VisualNode Build(ComponentContext context) => new Text("owner", TypeRole.BodyM);
        }
        public sealed class HandsAChoice(Owner owner, bool own) : Titled("choice", own ? owner.Mark : null);
        public sealed class HandsForSure(Owner owner) : Titled("sure", owner.Mark!);

        public abstract class Marked(IMark? mark = null) : StatelessComponent
        {
            public string Tone { get; init; } = "plain";
            public string Says() => (mark is null ? "none" : mark.Of("marked")) + "|" + Tone;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class SaysNothing : Marked;
        public abstract class HoldsNothing : Marked;
        public sealed class SaysNothingBelow : HoldsNothing;
        public sealed class SaysNothingEither : Marked { private readonly int _n; public SaysNothingEither(int n) { _n = n; } public int N => _n; }

        public abstract class Toned : StatelessComponent
        {
            private readonly IMark? _mark;
            public string Tone { get; init; } = "plain";
            protected Toned() { }
            protected Toned(IMark? mark) { _mark = mark; }
            public string Says() => (_mark is null ? "none" : _mark.Of("toned")) + "|" + Tone;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class TakesNothing : Toned;

        public abstract class Captioned(string caption = "caption", params string[] tags) : StatelessComponent
        {
            public string Tone { get; init; } = "plain";
            public string Says() => caption + "|" + tags.Length + "|" + Tone;
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        public sealed class LeavesItsCaption : Captioned;

        public sealed class Narrow : StatelessComponent
        {
            private readonly IMark? _mark;
            public Narrow(IMark? mine) : this(mine, "narrow") { }
            public Narrow(IMark? mark, string text) { _mark = mark; Text = text; }
            public string? Text { get; }
            public string Says() => _mark is null ? "none" : _mark.Of("n");
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Apart : StatelessComponent
        {
            private readonly IMark? _mark;
            public Apart(string text) { Text = text; }
            public Apart(string text, IMark? mark) { Text = text; _mark = mark; }
            public string Text { get; }
            public string Says() => Text + (_mark is null ? "none" : _mark.Of("a"));
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public static class Marks
        {
            public static string Log = "";
            public static IMark? Pick(bool any) => any ? new Dots(3) : null;
            public static IMark? Traced(string name) { Log += name; return new Dots(); }
            public static string Text(string name) { Log += name; return name; }
        }
        """;

    /// <summary>One that cannot work without its service, which the build refuses where the app registers none (EQ2116).</summary>
    private const string Needing = """

        public sealed class Needs(IMark mark, string text) : StatelessComponent
        {
            public string Says() => mark is null ? "none" : mark.Of(text);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("Passed", "return new Row(new Dots(), \"a\").Says();"),
        ("PassedWithNobodyRegisteringOne", "return new Mixed(\"a\", null, ink: new Blue()).Says();"),
        ("PassedBesideAnInitializer", "return new Row(new Dots(), \"a\", 7) { Tone = \"warm\" }.Says();"),
        ("PassedByATargetTypedNew", "Row row = new(new Dots(), \"b\"); return row.Says();"),
        ("PassedOutOfOrder", "Marks.Log = \"\"; var row = new Row(size: 4, text: Marks.Text(\"t\"), mark: Marks.Traced(\"m\")); return row.Says() + Marks.Log;"),
        ("PassedByAnotherComponent", "return new Outer(new Dots(2)).Says();"),
        ("PassedWhereItIsRequired", "return new Needs(new Dots(), \"n\").Says();"),
        ("PassedBeforeAParams", "return new Many(new Dots(), \"x\", \"y\").Says() + new Many(new Dots()).Says();"),
        ("PassedForATypeParameter", "return new Cell<IMark>(new Dots()).Says() + new Cell<IMark>(new Stars(), new Dots()).Says();"),
        ("Null", "return new Row(null, \"a\").Says();"),
        ("NullOfADefault", "return new Row(default, \"a\").Says() + new Row(default(IMark), \"b\").Says();"),
        ("NullWhereItIsRequired", "return new Needs(null!, \"a\").Says();"),
        ("NullWhenItRuns", "return new Row(Marks.Pick(false), \"a\").Says() + new Row(Marks.Pick(true), \"b\").Says();"),
        ("NullOfWhatIsNotFound", "return new Row(new List<IMark>().FirstOrDefault(), \"a\").Says() + new Row(new Dictionary<string, IMark>().GetValueOrDefault(\"k\"), \"b\").Says();"),
        ("NullOfAnElementNeverSet", "return new Row((new IMark?[2])[1], \"a\").Says();"),
        ("NullByAnotherComponent", "return new Outer(null).Says();"),
        ("OneItsOwnerReplaces", "return new Replaces(new Dots()).Says() + new Replaces(new Dots()) { Other = new Dots(2) }.Says();"),
        ("LeftOutAtTheEnd", "return new Mixed(\"a\").Says();"),
        ("LeftOutBetween", "return new Mixed(\"a\", size: 9).Says();"),
        ("LeftOutBesideAnInitializer", "return new Mixed(\"a\") { Tone = \"cool\" }.Says();"),
        ("LeftOutAlone", "return new Alone().Says();"),
        ("LeftOutBeforeAParams", "return new Many().Says() + new Many(rest: [\"z\"]).Says();"),
        ("ABaseHandedNull", "return new HandsNull().Says();"),
        ("ABaseHandedItsOwn", "return new HandsItsOwn(new Dots()).Says() + new HandsItsOwn(null).Says();"),
        ("ABaseHandedAnother", "return new HandsAnother().Says();"),
        ("ABaseLeftWithout", "return new LeavesItOut(\"left\").Says() + new LeavesItOutBefore().Says();"),
        ("ABaseHandedAChoice", "return new HandsAChoice(new Owner(), true).Says() + new HandsAChoice(new Owner { Mark = new Dots() }, true).Says() + new HandsAChoice(new Owner(), false).Says();"),
        ("ABaseHandedOneForSure", "return new HandsForSure(new Owner()).Says() + new HandsForSure(new Owner { Mark = new Dots() }).Says();"),
        ("ABaseNoCallNames", "return new SaysNothing().Says() + new SaysNothingEither(1).Says();"),
        ("ABaseNoCallNamesBesideAnInitializer", "return new SaysNothing { Tone = \"warm\" }.Says() + new SaysNothing { Key = \"k\" }.Says();"),
        ("ABaseUnderOneThatHoldsNothing", "return new SaysNothingBelow().Says() + new SaysNothingBelow { Tone = \"warm\" }.Says();"),
        ("ABaseThatMayTakeNothing", "return new TakesNothing().Says() + new TakesNothing { Tone = \"warm\" }.Says();"),
        ("ABaseThatTakesValues", "return new LeavesItsCaption().Says() + new LeavesItsCaption { Tone = \"warm\" }.Says();"),
        ("PassedToANarrowerConstructor", "return new Narrow(new Dots()).Says() + new Narrow(null).Says();"),
        ("TakenByAWiderConstructor", "return new Apart(\"a\").Says() + new Apart(\"b\", new Dots()).Says();"),
    ];

    /// <summary>The rows of the components that can work with no service.</summary>
    private static readonly (string Name, string Statements)[] Optional = [.. Cases.Where(row => !row.Statements.Contains("new Needs("))];

    /// <summary>The app registers a mark, and no ink.</summary>
    private const string Program = """
        using Microsoft.Extensions.DependencyInjection;

        App.Setup.Register(new ServiceCollection());

        namespace App
        {
            public static class Setup
            {
                public static void Register(IServiceCollection services) => services.AddSingleton<IMark, Stars>();
            }
        }
        """;

    /// <summary>A page the container builds beside the rows, whose service nobody hands but the container, and a layout.</summary>
    private const string BuiltByTheApp = """

        [Page("/built")]
        public sealed class Built(IMark mark, string text = "built", IInk? ink = null) : StatelessComponent
        {
            public string Says() => mark.Of(text) + "|" + (ink is null);
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        public sealed class Around : StatelessComponent
        {
            private readonly IMark? _mark;
            private readonly VisualNode _page;
            public Around(VisualNode page) { _page = page; }
            public Around(IMark? mark, VisualNode page) { _mark = mark; _page = page; }
            public string Says() => (_mark is null ? "none" : _mark.Of("around")) + "|" + (_page is null ? "no page" : "a page");
            public override VisualNode Build(ComponentContext context) => _page;
        }

        """;

    private static string PagesOf(string components, (string Name, string Statements)[] cases) => $$"""
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        namespace App;

        {{components}}

        """ + string.Concat(cases.Select(row => $$"""
        [Page("/{{row.Name}}")]
        public sealed class {{row.Name}} : StatelessComponent
        {
            public string Says() { {{row.Statements}} }
            public override VisualNode Build(ComponentContext context) => new Text(Says(), TypeRole.BodyM);
        }

        """));

    /// <summary>In an app that registers one, where the container's would be drawn in place of what the call hands.</summary>
    [SkippableFact]
    public void AComponent_HoldsWhatItIsHanded_WhateverTheAppRegisters() =>
        PagesOfAnApp.AssertSameAsDotNet(Program, PagesOf(Components + Needing + BuiltByTheApp, Cases), ["Built", .. Cases.Select(row => row.Name)]);

    /// <summary>In an app that registers none, whose container has nothing to answer, and refuses nothing that is handed.</summary>
    [SkippableFact]
    public void AComponent_HoldsWhatItIsHanded_InAnAppThatRegistersNone()
    {
        const string registersNone = """
            using Microsoft.Extensions.DependencyInjection;

            App.Setup.Register(new ServiceCollection());

            namespace App { public static class Setup { public static void Register(IServiceCollection services) { } } }
            """;
        PagesOfAnApp.AssertSameAsDotNet(registersNone, PagesOf(Components, Optional), [.. Optional.Select(row => row.Name)]);
    }

    /// <summary>A layout is built by the constructor that takes the page alone (<c>UseLayout</c>), the one the server calls,
    /// though its widest takes a service first.</summary>
    [SkippableFact]
    public void ALayout_IsBuiltAroundThePage_WhateverItsWidestConstructorTakesFirst() =>
        PagesOfAnApp.AssertSameAroundAPage(Program, PagesOf(Components + BuiltByTheApp, []), "Built", "Around");

    /// <summary>By itself, in TypeScript and in plain JavaScript.</summary>
    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AComponent_HoldsWhatItIsHanded_WhereNothingIsRegistered(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet("using System.Collections.Generic;\nusing System.Linq;\nusing eQuantic.UI.Primitives;\n" + Components + Needing, typeAnnotations, Cases);
}
