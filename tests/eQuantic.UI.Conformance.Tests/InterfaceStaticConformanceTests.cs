using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A static an interface declares runs as .NET runs it (#2655). An interface erases, so no module held
/// <c>IPlain.Make(9)</c>'s method, and the page threw where the call ran, the build having said nothing. Each read is
/// alone in a class of its own, which the module graph writes as a module of its own, since a module that names the
/// interface any other way would hide a missing import.
/// </summary>
public class InterfaceStaticConformanceTests
{
    /// <summary>Each kind of static, by each spelling C# reaches it with.</summary>
    private const string Spelled = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
        using Short = Shelf.Store.IPlain;
        using ShortMade = Shelf.Store.IMade<int>;
        namespace Shelf.Store
        {
            public interface IPlain
            {
                const int Max = 7;
                static int Hits = 3;
                static readonly List<string> All = new() { "first" };
                static string Name { get; set; } = "plain";
                static string Loud => Name.ToUpperInvariant();
                static string Make(int n) => "i" + n;
                static int Next() { Hits++; return Hits; }
                static event Action<int>? Rang;
                static void Ring(int n) => Rang?.Invoke(n);
                private static string Wrap(string t) => "<" + t + ">";
                static string Wrapped(string t) => Wrap(t);
                string Id { get; }
            }
            public interface IMade<T> { const int Wide = 9; static int Count = 1; static string Make(int n) => "m" + n; static T Same(T v) => v; static int Up() { Count++; return Count; } }
            public interface IOrdered { static int A = B + 1; static int B = 5; static string Log = ""; static IOrdered() { Log = "ran" + A; } static string Read() => Log; }
            public interface IBase { static string Hi() => "hi"; }
            public interface IDerived : IBase { static new string Hi() => "derived " + IBase.Hi(); }
            public interface IHost { public record Row(int N); public static class Tools { public static int Two() => 2; } static Row Of(int n) => new Row(n); public class Box { public int V = 4; } }
            public interface IDef { static string Tag = "t"; private static string W(string s) => "[" + s + "]"; string Show() => W(Tag); string Text { get; } }
            public class Thing : IDef { public string Text => "x"; }
            public record Rec(string Text) : IDef;
            public class Own : IPlain { public string Id => "own" + IPlain.Make(2); }
            public interface IShape { static IShape Of(string n) => new Dot(n); string Name { get; } }
            public record Dot(string Name) : IShape;
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            using static Shelf.Store.IPlain;
            public static class AMethod { public static string Go() => IPlain.Make(9); }
            public static class AField { public static int Go() => IPlain.Hits; }
            public static class AFieldWrite { public static int Go() { IPlain.Hits = 10; IPlain.Hits += 2; IPlain.Hits++; var r = IPlain.Hits; IPlain.Hits = 3; return r; } }
            public static class AProp { public static string Go() => IPlain.Name; }
            public static class APropComputed { public static string Go() => IPlain.Loud; }
            public static class AConst { public static int Go() => IPlain.Max; }
            public static class AList { public static string Go() => IPlain.All[0]; }
            public static class ANext { public static int Go() { IPlain.Hits = 3; return IPlain.Next() + IPlain.Hits; } }
            public static class AnEvent { public static int Go() { var s = 0; IPlain.Rang += n => s += n; IPlain.Ring(4); return s; } }
            public static class APrivate { public static string Go() => IPlain.Wrapped("a"); }
            public static class AGroup { public static string Go() { Func<int, string> f = IPlain.Make; return f(3); } }
            public static class ALinq { public static string Go() => string.Join(",", new[] { 1, 2 }.Select(IPlain.Make)); }
            public static class ByNs { public static string Go() => Shelf.Store.IPlain.Make(1); }
            public static class ByNsPart { public static string Go() => Store.IPlain.Make(1); }
            public static class ByGlobal { public static string Go() => global::Shelf.Store.IPlain.Make(1); }
            public static class ByAlias { public static string Go() => Short.Make(1); }
            public static class ByUsing { public static string Go() => Make(1) + Hits + Name; }
            public static class ByUsingConst { public static int Go() => Max; }
            public static class GMethod { public static string Go() => IMade<int>.Make(8); }
            public static class GConst { public static int Go() => IMade<int>.Wide; }
            public static class GSame { public static int Go() => IMade<int>.Same(5); }
            public static class GAlias { public static string Go() => ShortMade.Make(8); }
            public static class GClosed { public static string Go() { IMade<int>.Count = 1; IMade<string>.Count = 1; IMade<int>.Up(); IMade<int>.Up(); return IMade<int>.Count + "|" + IMade<string>.Count; } }
            public static class Ordered { public static string Go() => IOrdered.Read() + IOrdered.A; }
            public static class Derived { public static string Go() => IDerived.Hi() + IBase.Hi(); }
            public static class NestedRow { public static int Go() => IHost.Of(3).N + new IHost.Row(1).N; }
            public static class NestedTools { public static int Go() => IHost.Tools.Two(); }
            public static class NestedBox { public static int Go() => new IHost.Box().V; }
            public static class Defaults { public static string Go() => ((IDef)new Thing()).Show() + ((IDef)new Rec("r")).Show(); }
            public static class Implementer { public static string Go() => new Own().Id; }
            public static class Factory { public static string Go() => IShape.Of("d").Name; }
            public static class Named { public static string Go() => nameof(IPlain.Make); }
        }
        """;

    /// <summary>What a static does once it is reached: the interface that declares it, the defaults that call it, its
    /// closed types and the members C# has under one name.</summary>
    private const string Reached = """
        using System;
        using System.Collections.Generic;
        using System.Linq;
                using System.Threading.Tasks;
        namespace Shelf.Store
        {
            public interface IShape { static IShape Of(int n) => new Dot(n); static int Seen; int N { get; } string Show(int n) => "a" + n + Seen; string Tell() => Of(N + 1).N + "!"; }
            public interface ISquare : IShape { static string Side() => "side" + Of(4).N; }
            public interface IPlainChild : IShape { int Q { get; } }
            public record Dot(int N) : IShape;
            public record Sq(int N) : ISquare;
            public struct Cell : IShape { public int N => 6; }
            public interface IOver { static string F(int n) => "f" + n; string Show(int n) => "i"; string Show(string s) => "s"; }
            public interface IMoney { int V { get; } static IMoney operator +(IMoney a, IMoney b) => new Coin(a.V + b.V); static IMoney Zero => new Coin(0); }
            public record Coin(int V) : IMoney;
            public interface IGen<T> { static List<T> All { get; } = new(); static T Keep(T v) { All.Add(v); return v; } static int Size => All.Count; static string Both<U>(U u) => u + "|" + Size; string Hi() => "hi" + IPlainStat.Tag; }
            public interface IPlainStat { static string Tag = "t"; }
            public class GenUser : IGen<int> { }
            public interface INum<TSelf> where TSelf : INum<TSelf> { static abstract int Zero { get; } static virtual int One => 1; static int Two => 2; }
            public record Num : INum<Num> { public static int Zero => 0; }
            public interface IOnlyAbstract { static abstract int Zero { get; } }
            public class Outer { public interface IIn { static string Tag(int n) => "in" + n; static int Count = 2; } public static string Go() => IIn.Tag(IIn.Count); }
            public class Outer2 { public interface IIn { static string Tag(int n) => "two" + n; } }
            public interface IAsync { static async Task<int> Later(int n) { await Task.Yield(); return n * 2; } static IEnumerable<int> Many(int n) { for (var i = 0; i < n; i++) yield return i; } static bool Try(string s, out int v) { v = s.Length; return true; } static int Opt(int a, int b = 5) => a + b; static int Sum(params int[] v) => v.Sum(); }
            public interface ICased { static string Name => "n"; static int Length = 4; static Func<int, int> Twice { get; } = n => n * 2; private static readonly Dictionary<string, int> Map = new() { ["a"] = 1 }; static int Get(string k) => Map.TryGetValue(k, out var v) ? v : -1; }
            public partial interface IHalf { static string A() => "A"; }
            public partial interface IHalf { string B { get; } }
            public enum Kind { Small, Big }
            public interface IKinds { static Kind Default = Kind.Big; const Kind First = Kind.Big; static string Of(Kind k = Kind.Small) => k.ToString(); }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            using System.Threading.Tasks;
            using static Shelf.Store.IGen<string>;
            using static Shelf.Store.ICased;
            public static class DefaultCallsStatic { public static string Go() => ((IShape)new Dot(1)).Tell() + ((IShape)new Sq(2)).Tell() + ((IShape)new Cell()).Tell(); }
            public static class DefaultReadsState { public static string Go() { IShape.Seen = 8; return ((IShape)new Dot(1)).Show(3); } }
            public static class ThroughDerived { public static int Go() => ISquare.Of(7).N; }
            public static class ThroughDerivedWithout { public static int Go() => IPlainChild.Of(7).N + IPlainChild.Seen * 0; }
            public static class ThroughDerivedNs { public static int Go() => Shelf.Store.ISquare.Of(7).N; }
            public static class ThroughDerivedWrite { public static int Go() { ISquare.Seen = 5; ISquare.Seen += 1; return IShape.Seen; } }
            public static class DerivedOwn { public static string Go() => ISquare.Side(); }
            public static class Overloaded { public static string Go() => IOver.F(1); }
            public static class Operator { public static int Go() { IMoney a = new Coin(1), b = new Coin(2); return (a + b + IMoney.Zero).V; } }
            public static class GenState { public static string Go() { IGen<int>.All.Clear(); IGen<int>.Keep(1); IGen<int>.Keep(2); return IGen<int>.Size + "|" + IGen<double>.Size + "|" + IGen<int>.Both("x"); } }
            public static class GenUsing { public static string Go() { IGen<string>.All.Clear(); Keep("a"); return All[0] + Size; } }
            public static class GenGroup { public static int Go() { Func<int, int> f = IGen<int>.Keep; return f(4); } }
            public static class GenDefault { public static string Go() => ((IGen<int>)new GenUser()).Hi(); }
            public static class NumTwo { public static int Go() => INum<Num>.Two + Num.Zero; }
            public static class Nested { public static string Go() => Outer.IIn.Tag(1) + Outer2.IIn.Tag(1) + Outer.Go() + Outer.IIn.Count; }
            public static class NestedWrite { public static int Go() { Outer.IIn.Count = 9; var r = Outer.IIn.Count; Outer.IIn.Count = 2; return r; } }
            public static class Many { public static int Go() => IAsync.Many(4).Sum(); }
            public static class Try { public static int Go() => IAsync.Try("abc", out var v) ? v : 0; }
            public static class Opt { public static int Go() => IAsync.Opt(1) + IAsync.Opt(b: 2, a: 1); }
            public static class Params { public static int Go() => IAsync.Sum(1, 2, 3) + IAsync.Sum(); }
            public static class Cased { public static string Go() => ICased.Name + ICased.Length + ICased.Twice(4) + ICased.Get("a") + ICased.Get("b"); }
            public static class CasedBare { public static string Go() => Length + "" + Twice(4) + Get("a"); }
            public static class Partial { public static string Go() => IHalf.A(); }
            public static class Kinds { public static string Go() => IKinds.Of() + IKinds.Of(IKinds.Default) + IKinds.First; }
            public static class InLambda { public static string Go() { Func<int, string> f = n => Outer.IIn.Tag(n); return f(3); } }
            public static class Conditional { public static int? Go() => IShape.Of(3)?.N; }
            public static class Interpolated { public static string Go() => $"{IShape.Of(3).N}{ICased.Name}"; }
        }
        """;

    /// <summary>A field a case apart from a member of its interface, which a JavaScript class would hold on one name.</summary>
    private const string Cased = """
        namespace Shelf.Store
        {
            public interface ITally
            {
                private static int count;
                private const int step = 2;
                static int Count => count;
                static int Step => step;
                static void Add() => count += step;
                string Told() => "n" + count;
            }
            public class Tally : ITally { }
            public interface ITallied<T>
            {
                private static int count;
                static int Count { get => count; set => count = value * 2; }
                static void Add() => count++;
            }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            public static class ACaseApart { public static string Go() { ITally.Add(); ITally.Add(); return ITally.Count + "|" + ITally.Step + "|" + ((ITally)new Tally()).Told(); } }
            public static class ACaseApartClosed { public static string Go() { ITallied<int>.Count = 3; ITallied<int>.Add(); ITallied<string>.Add(); return ITallied<int>.Count + "|" + ITallied<string>.Count; } }
        }
        """;

    private static readonly string[] CasedReads = ["ACaseApart", "ACaseApartClosed"];

    /// <summary>What a generic interface keeps, and where: what its operators change on the closed type they are of, and
    /// a constant on the interface, whatever closes it.</summary>
    private const string Held = """
        using System;
        namespace Shelf.Store
        {
            public interface IVec<T>
            {
                static int Made;
                int N { get; }
                static IVec<T> operator +(IVec<T> a, IVec<T> b) { Made++; return b; }
                static IVec<T> operator -(IVec<T> a) { Made += 10; return a; }
                static IVec<T> operator ++(IVec<T> a) { Made += 100; return a; }
                static int Twice(IVec<T> a) { var r = a + a + a; return Made; }
            }
            public record Whole(int N) : IVec<int>;
            public record Text(int N) : IVec<string>;
            public interface ICounted<T>
            {
                const int Max = 3;
                protected const string Tag = "c";
                static int Seen = 1;
                int Next() => Max;
                int Named() => ICounted<T>.Max + 1;
                string Told => Tag + Max;
                static int Room() => Max - Seen;
                static Func<int> Later() => () => Max * 2;
            }
            public class Counted : ICounted<int> { }
            public record CountedRow(int N) : ICounted<string>;
            public struct CountedCell : ICounted<int> { }
            public interface ISum<T> where T : System.Numerics.INumber<T> { T Add(T a, T b) => a + b; bool Less(T a, T b) => a < b; }
            public class Sum : ISum<int> { }
            public static class Cache<T> { public const int Size = 4; public static int Hits; public static int Free() => Size - Hits; }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            public static class Plus { public static string Go() { IVec<int>.Made = 0; IVec<string>.Made = 0; IVec<int> a = new Whole(1), b = new Whole(2); var r = a + b; r = r + a; return r.N + "|" + IVec<int>.Made + "|" + IVec<string>.Made; } }
            public static class PlusBoth { public static string Go() { IVec<int>.Made = 0; IVec<string>.Made = 0; IVec<int> a = new Whole(1); IVec<string> t = new Text(5); var r = a + a; var s = t + t + t; return IVec<int>.Made + "|" + IVec<string>.Made; } }
            public static class PlusAssigned { public static string Go() { IVec<int>.Made = 0; IVec<int> a = new Whole(1); a += new Whole(7); return a.N + "|" + IVec<int>.Made; } }
            public static class Minus { public static string Go() { IVec<int>.Made = 0; IVec<int> a = new Whole(4); a = -a; a++; return a.N + "|" + IVec<int>.Made; } }
            public static class PlusInside { public static int Go() { IVec<int>.Made = 0; return IVec<int>.Twice(new Whole(1)); } }
            public static class InADefault { public static int Go() => ((ICounted<int>)new Counted()).Next(); }
            public static class InARecordsDefault { public static int Go() => ((ICounted<string>)new CountedRow(1)).Next(); }
            public static class InAStructsDefault { public static int Go() => ((ICounted<int>)new CountedCell()).Next(); }
            public static class NamedInADefault { public static int Go() => ((ICounted<int>)new Counted()).Named(); }
            public static class InADefaultsGetter { public static string Go() => ((ICounted<int>)new Counted()).Told; }
            public static class ANumbersOperator { public static string Go() => ((ISum<int>)new Sum()).Add(2, 3) + "|" + ((ISum<int>)new Sum()).Less(2, 3); }
            public static class InItsOwnCode { public static int Go() => ICounted<int>.Room() + ICounted<int>.Later()(); }
            public static class FromOutside { public static int Go() => ICounted<int>.Max + Cache<int>.Size; }
            public static class Any { public static int Room<T>(T v) => ICounted<T>.Max + Cache<T>.Size; }
            public static class WithAnOpenType { public static int Go() => Any.Room("a"); }
            public static class InAStaticClass { public static int Go() { Cache<int>.Hits = 1; return Cache<int>.Free() * 10 + Cache<string>.Free(); } }
        }
        """;

    /// <summary>An interface declared in a generic type has a set of statics for each closed type of its owner, as C#'s,
    /// which calls it generic too.</summary>
    private const string Owned = """
        using System;
        namespace Shelf.Store
        {
            public class Outer<T>
            {
                public interface IIn
                {
                    const int Max = 6;
                    static int Count;
                    static T? Last;
                    static void Add() => Count++;
                    static T Keep(T v) { Last = v; Add(); return v; }
                    static int Twice() { Add(); Add(); return Count; }
                    string Told() => "m" + Max;
                }
                public interface IPair<U> { static int Count; static string Of(T a, U b) { Count++; return a + "," + b + Count; } }
            }
            public class Inside : Outer<int>.IIn { }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            using static Shelf.Store.Outer<double>.IIn;
            public static class Counted { public static string Go() { Outer<int>.IIn.Count = 0; Outer<string>.IIn.Count = 0; Outer<int>.IIn.Add(); Outer<int>.IIn.Add(); Outer<string>.IIn.Add(); return Outer<int>.IIn.Count + "|" + Outer<string>.IIn.Count; } }
            public static class Kept { public static string Go() { Outer<int>.IIn.Keep(4); Outer<string>.IIn.Keep("a"); return Outer<int>.IIn.Last + "|" + Outer<string>.IIn.Last; } }
            public static class ByUsingStatic { public static string Go() { Count = 1; return Twice() + "|" + Outer<double>.IIn.Count + "|" + Outer<float>.IIn.Count; } }
            public static class AsAGroup { public static string Go() { Func<int> f = Outer<long>.IIn.Twice; f(); return f() + "|" + Outer<short>.IIn.Count; } }
            public static class WithItsOwnParameter { public static string Go() => Outer<int>.IPair<string>.Of(1, "a") + Outer<int>.IPair<string>.Of(2, "b") + Outer<string>.IPair<int>.Of("c", 3) + Outer<string>.IPair<string>.Of("d", "e") + Outer<int>.IPair<int>.Count; }
            public static class ItsConstantInADefault { public static string Go() => ((Outer<int>.IIn)new Inside()).Told() + Outer<int>.IIn.Max; }
        }
        """;

    private static readonly string[] OwnedReads =
        ["Counted", "Kept", "ByUsingStatic", "AsAGroup", "WithItsOwnParameter", "ItsConstantInADefault"];

    /// <summary>Interfaces of one name and another arity are different interfaces.</summary>
    private const string OfOneName = """
        namespace Shelf.Store
        {
            public interface IResult { static int Made; static string Of(int n) { Made++; return "none" + n; } }
            public interface IResult<T> : IResult { static new int Made = 10; static new string Of(int n) { Made++; return "one" + n; } }
            public interface IResult<T, U> { static int Made = 20; static string Of(T a, U b) { Made++; return "two" + a + b; } }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            public static class ByArity { public static string Go() { IResult.Made = 0; return IResult.Of(1) + IResult<int>.Of(2) + IResult<int, string>.Of(3, "x") + "|" + IResult.Made + "|" + IResult<int>.Made + "|" + IResult<string>.Made + "|" + IResult<int, string>.Made; } }
        }
        """;

    /// <summary>The two halves of a partial static are one member.</summary>
    private const string InHalves = """
        using System;
        namespace Shelf.Store
        {
            public partial interface IParts
            {
                private static int held = 5;
                static partial int Count { get; }
                static partial int Count { get => held; }
                static partial event Action? Rang;
                static partial event Action? Rang { add { held++; } remove { held--; } }
            }
            public partial interface IGauge
            {
                static partial int Level { get; set; } = 5;
                static partial int Level { get => field; set => field = value * 2; }
            }
            public partial interface IOrder
            {
                static partial int First { get; } = Next();
                static int Second = Next();
                static partial int First { get => field; }
                static int Next() => ++calls;
                private static int calls;
            }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            public static class APartialMember { public static string Go() { var before = IParts.Count; Action h = () => { }; IParts.Rang += h; var during = IParts.Count; IParts.Rang -= h; return before + "|" + during + "|" + IParts.Count; } }
            public static class AStart { public static string Go() { var before = IGauge.Level; IGauge.Level = 4; return before + "|" + IGauge.Level; } }
            public static class AStartInOrder { public static string Go() => IOrder.First + "|" + IOrder.Second; }
        }
        """;

    /// <summary>What C# does with any static, done with an interface's: a generic method's group written with its type
    /// arguments, a value held as <c>object</c> or as <c>Enum</c>, and the out of a record's own <c>Deconstruct</c>.</summary>
    private const string AsAnyStatic = """
        using System;
        namespace Shelf.Store
        {
            public record Pair(int A, int B);
            public interface IPicks
            {
                static int Held = 1;
                static object Day = DayOfWeek.Friday;
                static Enum Kind { get; } = DayOfWeek.Monday;
                static T Pick<T>(T value) { Held++; return value; }
                static int Inside() { Func<int, int> pick = Pick<int>; return pick(3); }
            }
            public interface ICounted<T>
            {
                static int Count;
                static object Last = DayOfWeek.Sunday;
                static U Pass<U>(U value) { Count++; return value; }
                static string Inside() { Func<string, string> pass = Pass<string>; return pass("in") + Count; }
            }
            public partial interface IHalves
            {
                static partial object Day { get; set; } = DayOfWeek.Tuesday;
                static partial object Day { get => field; set => field = value; }
            }
        }
        namespace Shelf.Web
        {
            using Shelf.Store;
            using static Shelf.Store.IPicks;
            public static class AGroupInside { public static int Go() => IPicks.Inside(); }
            public static class AGroupByName { public static string Go() { Func<int, int> pick = IPicks.Pick<int>; IPicks.Held = 1; return pick(4) + "|" + IPicks.Held; } }
            public static class AGroupByUsing { public static string Go() { Func<string, string> pick = Pick<string>; return pick("u"); } }
            public static class AGroupOfAClosedType { public static string Go() { ICounted<int>.Count = 0; ICounted<string>.Count = 5; Func<int, int> pass = ICounted<int>.Pass<int>; pass(1); return ICounted<int>.Inside() + "|" + ICounted<int>.Count + "|" + ICounted<string>.Count; } }
            public static class ABoxedValue { public static string Go() => IPicks.Day + "|" + (IPicks.Day is DayOfWeek) + "|" + (IPicks.Day is int) + "|" + IPicks.Kind + "|" + ICounted<int>.Last; }
            public static class ABoxedStart { public static string Go() { var before = IHalves.Day; IHalves.Day = 4; return before + "|" + (before is DayOfWeek) + "|" + (IHalves.Day is DayOfWeek); } }
            public static class AnOut { public static string Go() { new Pair(7, 8).Deconstruct(out IPicks.Held, out ICounted<bool>.Count); return IPicks.Held + "|" + ICounted<bool>.Count; } }
        }
        """;

    private static readonly string[] AsAnyStaticReads =
    [
        "AGroupInside", "AGroupByName", "AGroupByUsing", "AGroupOfAClosedType", "ABoxedValue", "ABoxedStart", "AnOut"
    ];

    private static readonly string[] SpelledReads =
    [
        "AMethod", "AField", "AFieldWrite", "AProp", "APropComputed", "AConst", "AList", "ANext", "AnEvent",
        "APrivate", "AGroup", "ALinq", "ByNs", "ByNsPart", "ByGlobal", "ByAlias", "ByUsing", "ByUsingConst",
        "GMethod", "GConst", "GSame", "GAlias", "GClosed", "Ordered", "Derived", "NestedRow", "NestedTools",
        "NestedBox", "Defaults", "Implementer", "Factory", "Named"
    ];

    private static readonly string[] ReachedReads =
    [
        "DefaultCallsStatic", "DefaultReadsState", "ThroughDerived", "ThroughDerivedWithout", "ThroughDerivedNs",
        "ThroughDerivedWrite", "DerivedOwn", "Overloaded", "Operator", "GenState", "GenUsing", "GenGroup",
        "GenDefault", "NumTwo", "Nested", "NestedWrite", "Many", "Try", "Opt", "Params", "Cased", "CasedBare",
        "Partial", "Kinds", "InLambda", "Conditional", "Interpolated"
    ];

    private static readonly string[] HeldReads =
    [
        "Plus", "PlusBoth", "PlusAssigned", "Minus", "PlusInside", "InADefault", "InARecordsDefault",
        "InAStructsDefault", "NamedInADefault", "InADefaultsGetter", "InItsOwnCode", "FromOutside", "WithAnOpenType",
        "InAStaticClass", "ANumbersOperator"
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatic_IsReachedByEverySpelling(bool annotate) => Check(Spelled, SpelledReads, annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatic_IsTheInterfacesThatDeclaresIt(bool annotate) => Check(Reached, ReachedReads, annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatic_IsKeptWhereDotNetKeepsIt(bool annotate) => Check(Held, HeldReads, annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AField_ACaseApartFromAMember_IsItsOwn(bool annotate) => Check(Cased, CasedReads, annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatic_OfAnInterfaceInAGenericType_IsItsClosedOwners(bool annotate) => Check(Owned, OwnedReads, annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void InterfacesOfOneName_AreToldApartByTheirArity(bool annotate) => Check(OfOneName, ["ByArity"], annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStaticInTwoHalves_IsOneMember(bool annotate) => Check(InHalves, ["APartialMember", "AStart", "AStartInOrder"], annotate);

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AStatic_IsUsedAsAnyStaticIs(bool annotate) => Check(AsAnyStatic, AsAnyStaticReads, annotate);

    private static void Check(string source, string[] reads, bool annotate)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No bun binary available for JS execution.");
        ModuleGraph.AssertSameAsDotNet(source, annotate, [.. reads.Select(read => (read, $"return Shelf.Web.{read}.Go();"))]);
    }
}
