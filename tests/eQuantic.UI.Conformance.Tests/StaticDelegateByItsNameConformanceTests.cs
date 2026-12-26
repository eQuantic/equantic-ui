using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A delegate held in a static, called by its bare name, is called on the type that declares it (#2701).
/// <c>Twice(n)</c> in an instance method was written <c>this.twice(n)</c>, which the instance never had, and the page
/// threw where the call ran.
/// </summary>
public class StaticDelegateByItsNameConformanceTests
{
    private const string Source = """
        using System;
        namespace Shelf.Store {
          public class Tool {
            public static Func<int, int> Twice = n => n * 2;
            public static Func<int, int>? Maybe { get; set; } = n => n + 1;
            public static Func<int, int> Computed => n => n + 10;
            public static event Action<int>? Rang; public static int Heard;
            public int Field(int n) => Twice(n);
            public int Prop(int n) => Maybe!(n);
            public int Comp(int n) => Computed(n);
            public int Cond(int n) => Maybe?.Invoke(n) ?? 0;
            public int InLambda(int n) { Func<int> f = () => Twice(n); return f(); }
            public int Raise(int n) { Heard = 0; Action<int> h = x => Heard += x; Rang += h; Rang(n); Rang?.Invoke(n); Rang -= h; return Heard + (Rang == null ? 100 : 0); }
            public static int RaiseStatic(int n) { Heard = 0; Action<int> h = x => Heard += x; Rang += h; Rang(n); Rang?.Invoke(n); Rang -= h; return Heard + (Rang == null ? 100 : 0); }
            public static int OwnStatic(int n) => Twice(n);
            public Func<int, int> Held = n => n + 20;
            public int OnTheInstance(int n) => Held(n);
            public int InALocal(int n) { Func<int, int> twice = x => x + 30; return twice(n); }
          }
          public class Bell {
            public static event Action<int>? Rang; public static int Heard;
            public void Ring(int n) => Rang?.Invoke(n);
            public void RingBare(int n) { if (Rang != null) Rang(n); }
            public void Listen() => Rang += Hear;
            public void Leave() => Rang -= Hear;
            static void Hear(int n) => Heard += n;
            static Action<int>? _own;
            public static event Action<int> Own { add => _own += value; remove => _own -= value; }
            public void ListenOwn() => Own += Hear;
            public void RingOwn(int n) => _own?.Invoke(n);
          }
          public interface IBell {
            static event Action<int>? Rang; static int Heard;
            void Ring(int n) => Rang?.Invoke(n);
            void RingBare(int n) { if (Rang != null) Rang(n); }
            void Listen() => Rang += Hear;
            static void Hear(int n) => Heard += n;
          }
          public class Chime : IBell { }
          public record Rec(int N) { static readonly Func<int, int> Thrice = n => n * 3; public int Go() => Thrice(N); }
          public struct Cell { static Func<int, int> Thrice = n => n * 3; public int N; public int Go() => Thrice(N); }
          public class Child : Tool { public int Base(int n) => Twice(n); }
          public class Gen<T> { static Func<int, int> Four = n => n * 4; public int Go(int n) => Four(n); }
        }
        namespace Shelf.Store
        {
          public class Cased { public static Func<int, int> Twice { get; } = n => n * 2; public static Func<int, int> Thrice = n => n * 3; }
          public interface ICased { static Func<int, int> Twice { get; } = n => n * 2; static Func<int, int> Thrice = n => n * 3; }
        }
        namespace Shelf.Web
        {
          using static Shelf.Store.Cased;
          public static class CTwice { public static int Go() => Twice(4); }
          public static class CThrice { public static int Go() => Thrice(4); }
        }
        namespace Shelf.Web2
        {
          using static Shelf.Store.ICased;
          public static class ITwice { public static int Go() => Twice(4); }
          public static class IThrice { public static int Go() => Thrice(4); }
        }
        """;

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStaticDelegate_IsCalledOnTheTypeThatDeclaresIt(bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(Source, annotate,
            ("a field", "return new Shelf.Store.Tool().Field(3);"),
            ("a property", "return new Shelf.Store.Tool().Prop(3);"),
            ("a computed property", "return new Shelf.Store.Tool().Comp(3);"),
            ("a conditional call", "return new Shelf.Store.Tool().Cond(3);"),
            ("in a lambda", "return new Shelf.Store.Tool().InLambda(3);"),
            ("an event raised by an instance", "return new Shelf.Store.Tool().Raise(3);"),
            ("an event raised by a static", "return Shelf.Store.Tool.RaiseStatic(3);"),
            ("an event heard by its type's name", "Shelf.Store.Bell.Heard = 0; Action<int> h = n => Shelf.Store.Bell.Heard += n; Shelf.Store.Bell.Rang += h; new Shelf.Store.Bell().Ring(3); new Shelf.Store.Bell().RingBare(4); Shelf.Store.Bell.Rang -= h; new Shelf.Store.Bell().Ring(5); return Shelf.Store.Bell.Heard;"),
            ("an event another instance hears", "Shelf.Store.Bell.Heard = 0; var a = new Shelf.Store.Bell(); a.Listen(); new Shelf.Store.Bell().Ring(3); new Shelf.Store.Bell().Leave(); a.Ring(5); return Shelf.Store.Bell.Heard;"),
            ("an event with accessors", "Shelf.Store.Bell.Heard = 0; new Shelf.Store.Bell().ListenOwn(); new Shelf.Store.Bell().RingOwn(3); return Shelf.Store.Bell.Heard;"),
            ("an interface's event raised by a default", "Shelf.Store.IBell.Heard = 0; Shelf.Store.IBell bell = new Shelf.Store.Chime(); Action<int> h = n => Shelf.Store.IBell.Heard += n; Shelf.Store.IBell.Rang += h; bell.Ring(3); bell.RingBare(4); Shelf.Store.IBell.Rang -= h; bell.Ring(5); return Shelf.Store.IBell.Heard;"),
            ("an interface's event a default hears", "Shelf.Store.IBell.Heard = 0; Shelf.Store.IBell bell = new Shelf.Store.Chime(); bell.Listen(); ((Shelf.Store.IBell)new Shelf.Store.Chime()).Ring(3); return Shelf.Store.IBell.Heard;"),
            ("in a static method", "return Shelf.Store.Tool.OwnStatic(3);"),
            ("one on the instance", "return new Shelf.Store.Tool().OnTheInstance(3);"),
            ("one in a local", "return new Shelf.Store.Tool().InALocal(3);"),
            ("in a record", "return new Shelf.Store.Rec(3).Go();"),
            ("in a struct", "return new Shelf.Store.Cell { N = 3 }.Go();"),
            ("in a derived class", "return new Shelf.Store.Child().Base(3);"),
            ("in a generic class", "return new Shelf.Store.Gen<string>().Go(3);"),
            ("a class's field by using static", "return Shelf.Web.CThrice.Go();"),
            ("a class's property by using static", "return Shelf.Web.CTwice.Go();"),
            ("an interface's field by using static", "return Shelf.Web2.IThrice.Go();"),
            ("an interface's property by using static", "return Shelf.Web2.ITwice.Go();"));
    }
}
