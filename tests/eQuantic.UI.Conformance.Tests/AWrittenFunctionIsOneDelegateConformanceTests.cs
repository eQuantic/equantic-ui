using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A local function, a lambda and an anonymous method that capture no variable are one delegate for their object and the
/// place they are written at, however many times the member runs, so <c>-=</c> finds what an earlier run added. In the
/// browser each run made another, and a handler an app took away went on being called (#3361). One that captures a variable
/// is another at each run on both sides.
/// </summary>
public class AWrittenFunctionIsOneDelegateConformanceTests
{
    private const string Source = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using eQuantic.UI.Primitives;

        public static class Solo { public static int Heard; }

        public class Toggles
        {
            private const int Step = 2;
            private Action? _held;
            public int Count;
            public event Action? Rang;
            public event Action<int>? Told;
            public void Ring() => Rang?.Invoke();
            public void Tell(int n) => Told?.Invoke(n);
            public void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleBlock(bool on) { if (on) Rang += Hear; else Rang -= Hear; void Hear() { var step = Step; Count += step; } }
            public void ToggleStatic(bool on) { static void Hear() => Solo.Heard++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleLambda(bool on) { Action hear = static () => Solo.Heard++; if (on) Rang += hear; else Rang -= hear; }
            public void ToggleOverThis(bool on) { Action hear = () => Count++; if (on) Rang += hear; else Rang -= hear; }
            public void ToggleAnonymous(bool on) { Action hear = delegate { Count++; }; if (on) Rang += hear; else Rang -= hear; }
            public void ToggleTaking(bool on) { void Hear(int n) => Count += n; if (on) Told += Hear; else Told -= Hear; }
            public void ToggleThrough(bool on) { void Hear() => Add(); void Add() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleConstant(bool on) { const int step = 3; void Hear() => Count += step; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleGeneric(bool on) { void Hear<T>() => Count++; if (on) Rang += Hear<int>; else Rang -= Hear<int>; }
            public void ToggleOtherGeneric(bool on) { void Hear<T>() => Count++; if (on) Rang += Hear<int>; else Rang -= Hear<string>; }
            public void ToggleChosen(bool on, bool first) { Action hear = first ? () => Count++ : () => Count += 10; if (on) Rang += hear; else Rang -= hear; }
            public void ToggleOf<T>(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleVariable(bool on, int by) { void Hear() => Count += by; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleVariableLambda(bool on, int by) { Action hear = () => Count += by; if (on) Rang += hear; else Rang -= hear; }
            public void ToggleVariableThrough(bool on, int by) { void Hear() => Add(); void Add() => Count += by; if (on) Rang += Hear; else Rang -= Hear; }
            public void Once() { void Hear() { Count++; Rang -= Hear; } Rang += Hear; }
            public Action Given() => () => Count++;
            public Action GivenStatic => static () => Solo.Heard++;
            public Action Inner() { Func<Action> make = () => () => Count++; return make(); }
            public bool Keeps() { var before = _held; _held = () => Count++; return before == _held; }
            public bool Alike() { void Hear() => Count++; Action a = Hear, b = Hear; return a == b; }
            public bool AlikeByVariable(int by) { void Hear() => Count += by; Action a = Hear, b = Hear; return a == b; }
            public Action Two(bool first) { if (first) { void Hear() => Count++; return Hear; } else { void Hear() => Count += 5; return Hear; } }
            public void Hook(Action hear, bool on) { if (on) Rang += hear; else Rang -= hear; }
            public void Handed(bool on) => Hook(() => Count++, on);
            public void HandedOn(Action hear, bool on) => Hook(hear, on);
            public void HandedTwice(bool on) => HandedOn(() => Count++, on);
            public int Called() { int Twice(int n) => n * 2; Func<int, int> next = n => n + 1; return Twice(3) + next(4); }
            public string Walked() { int Twice(int n) => n * 2; return string.Join(",", new[] { 1, 2 }.Select(Twice).Select(n => n + 1)); }
        }

        public class Derived : Toggles
        {
            public void Toggle(bool on, string other) { void Hear() => Count += 100; Toggle(on); if (on) Rang2 += Hear; else Rang2 -= Hear; }
            public event Action? Rang2;
            public void Ring2() => Rang2?.Invoke();
        }

        public class Primary(int by)
        {
            public int Count;
            public event Action? Rang;
            public void Ring() => Rang?.Invoke();
            public void Toggle(bool on) { void Hear() => Count += by; if (on) Rang += Hear; else Rang -= Hear; }
        }

        public static class Alone
        {
            public static int Count;
            public static event Action? Rang;
            public static void Ring() => Rang?.Invoke();
            public static void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
            public static void ToggleLambda(bool on) { Action hear = () => Count++; if (on) Rang += hear; else Rang -= hear; }
        }

        public static class Stateless
        {
            public static void Toggle(Toggles at, bool on) { static void Hear() => Solo.Heard++; if (on) at.Rang += Hear; else at.Rang -= Hear; }
            public static Action Given() => () => Solo.Heard++;
        }

        public class Screen : StatelessComponent
        {
            public int Count;
            public event Action? Rang;
            public void Ring() => Rang?.Invoke();
            public void Toggle(bool on) { void Hear() => Count++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleStatic(bool on) { static void Hear() => Solo.Heard++; if (on) Rang += Hear; else Rang -= Hear; }
            public void ToggleLambda(bool on) { Action hear = static () => Solo.Heard++; if (on) Rang += hear; else Rang -= hear; }
            public override VisualNode Build(ComponentContext context) => new Text("a");
        }

        public record Entry(string Name, Action Go);

        public class Menu
        {
            public int Opened;
            public Entry Home() => new("Home", () => Opened++);
            public Entry Of(int by) => new("Home", () => Opened += by);
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AHandlerWrittenInAMember_IsTakenAwayByTheNextRun(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a local function over this", Rung("Toggle")),
            ("one with a block, handed on before it is written", Rung("ToggleBlock")),
            ("a static local function", Rung("ToggleStatic")),
            ("a lambda that captures nothing", Rung("ToggleLambda")),
            ("a lambda over this", Rung("ToggleOverThis")),
            ("an anonymous method", Rung("ToggleAnonymous")),
            ("one that takes an argument", "var t = new Toggles(); t.ToggleTaking(true); t.Tell(3); t.ToggleTaking(false); t.Tell(3); return t.Count;"),
            ("one that calls another", Rung("ToggleThrough")),
            ("one that reads a constant", Rung("ToggleConstant")),
            ("a generic one", Rung("ToggleGeneric")),
            ("a generic one of another type", Rung("ToggleOtherGeneric")),
            ("one of a generic method", Rung("ToggleOf<int>")),
            ("one of two lambdas", "var t = new Toggles(); t.ToggleChosen(true, true); t.ToggleChosen(false, false); t.Ring(); t.ToggleChosen(false, true); t.Ring(); return t.Count;"),
            ("a lambda handed to a method that takes it away", Rung("Handed")),
            ("through two methods", Rung("HandedTwice")),
            ("one that takes itself away", "var t = new Toggles(); t.Once(); t.Ring(); t.Ring(); return t.Count;"),
            ("of a class with a parameter list", "var t = new Primary(4); t.Toggle(true); t.Ring(); t.Toggle(false); t.Ring(); return t.Count;"),
            ("of a static class", "Alone.Count = 0; Alone.Toggle(true); Alone.Ring(); Alone.Toggle(false); Alone.Ring(); return Alone.Count;"),
            ("a lambda of a static class", "Alone.Count = 0; Alone.ToggleLambda(true); Alone.Ring(); Alone.ToggleLambda(false); Alone.Ring(); return Alone.Count;"),
            ("of a class of functions", "Solo.Heard = 0; var t = new Toggles(); Stateless.Toggle(t, true); t.Ring(); Stateless.Toggle(t, false); t.Ring(); return Solo.Heard;"),
            ("of a derived class and its base", "var t = new Derived(); t.Toggle(true, \"\"); t.Ring(); t.Ring2(); t.Toggle(false, \"\"); t.Ring(); t.Ring2(); return t.Count;"),
            ("of a component", "var t = new Screen(); t.Toggle(true); t.Ring(); t.Toggle(false); t.Ring(); return t.Count;"),
            ("a static one of a component", "Solo.Heard = 0; var t = new Screen(); t.ToggleStatic(true); t.Ring(); t.ToggleStatic(false); t.Ring(); return Solo.Heard;"),
            ("a lambda of a component", "Solo.Heard = 0; var t = new Screen(); t.ToggleLambda(true); t.Ring(); t.ToggleLambda(false); t.Ring(); return Solo.Heard;"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AFunctionOverAVariable_IsAnotherAtEachRun(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a local function", RungBy("ToggleVariable")),
            ("a lambda", RungBy("ToggleVariableLambda")),
            ("one that calls another over it", RungBy("ToggleVariableThrough")),
            ("one run's own is one", "var t = new Toggles(); return $\"{t.Alike()}|{t.AlikeByVariable(1)}\";"));
    }

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADelegateAMemberAnswers_IsOneForItsObjectAndItsPlace(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("over this", "Toggles t = new(), u = new(); return $\"{t.Given() == t.Given()}|{t.Given() == u.Given()}|{t.Given().Equals(t.Inner())}\";"),
            ("over nothing", "Toggles t = new(), u = new(); return $\"{t.GivenStatic == t.GivenStatic}|{t.GivenStatic == u.GivenStatic}|{t.GivenStatic == Stateless.Given()}|{Stateless.Given() == Stateless.Given()}\";"),
            ("of a lambda in a lambda", "var t = new Toggles(); return t.Inner() == t.Inner();"),
            ("two of one name in two blocks", "var t = new Toggles(); t.Two(true)(); t.Two(false)(); return $\"{t.Count}|{t.Two(true) == t.Two(true)}|{t.Two(true) == t.Two(false)}\";"),
            ("kept in a field", "var t = new Toggles(); return $\"{t.Keeps()}|{t.Keeps()}\";"),
            ("in a set", "var t = new Toggles(); return new HashSet<Action> { t.Given(), t.Given(), new Toggles().Given() }.Count;"),
            ("in a record", "var m = new Menu(); return $\"{m.Home() == m.Home()}|{m.Home() == new Menu().Home()}|{m.Of(1) == m.Of(1)}\";"),
            ("each over its own object", "Toggles t = new(), u = new(); t.Given()(); t.Given()(); u.Given()(); return $\"{t.Count}|{u.Count}\";"),
            ("called and walked", "var t = new Toggles(); return $\"{t.Called()}|{t.Walked()}\";"));
    }

    private static string Rung(string toggle) =>
        $"Solo.Heard = 0; var t = new Toggles(); t.{toggle}(true); t.Ring(); t.{toggle}(false); t.Ring(); t.Ring(); return $\"{{t.Count}}|{{Solo.Heard}}\";";

    private static string RungBy(string toggle) =>
        $"var t = new Toggles(); t.{toggle}(true, 1); t.Ring(); t.{toggle}(false, 1); t.Ring(); return t.Count;";
}
