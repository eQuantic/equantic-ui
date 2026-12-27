using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>What is handed by reference, as the runtime's <c>tsc</c> reads it: a local declared with nothing, a part a
/// deconstruction discards, a null left in an <c>out</c> whose type admits none, a delegate's parameter, a value the call
/// holds by another name (#2652), a delegate it is handed and calls, a default a call leaves out, and an array another replaces.</summary>
public static class EmittedReferences
{
    public static EmittedMeter Kept;

    public static void Fill(out EmittedMeter meter) => meter = new EmittedMeter(3);

    public static int Raise(ref EmittedMeter meter, int by) { meter.Value += by; return meter.Value; }

    public static int Read(ref EmittedMeter written, in EmittedMeter read) { written.Value = 9; return read.Value; }

    public static void Swap<T>(ref T one, ref T other) { var held = one; one = other; other = held; }

    public static bool First<T>(List<T> items, [MaybeNullWhen(false)] out T found)
    {
        if (items.Count > 0) { found = items[0]; return true; }
        found = default;
        return false;
    }

    public static bool Name(int at, [MaybeNullWhen(false)] out string name) { name = at > 0 ? "a" : null; return at > 0; }

    public static bool Number(string text, out int number) => int.TryParse(text, out number);

    public static void Lift(ref EmittedTone tone) => tone = EmittedTone.High;

    public static void When(out DateTime when) => when = new DateTime(2020, 1, 2);

    public static int Locals()
    {
        int number;
        if (!Number("5", out number)) return 0;
        decimal money;
        money = 1m;
        Swap(ref money, ref money);
        EmittedTone tone;
        tone = EmittedTone.Low;
        Lift(ref tone);
        DateTime when;
        When(out when);
        EmittedMeter meter;
        Fill(out meter);
        return number + (int)money + when.Year + meter.Value + (tone == EmittedTone.High ? 1 : 0);
    }

    public static int Parts(EmittedMeter meter)
    {
        var (value, _) = meter;
        int next;
        (_, next) = meter;
        var total = value + next;
        foreach (var (_, each) in new[] { meter, new EmittedMeter(2) }) total += each;
        return total;
    }

    public static int Same()
    {
        var meter = new EmittedMeter(1);
        meter.Both(ref meter);
        Kept = meter;
        Kept.Both(ref Kept);
        return Read(ref meter, in meter) + meter.Raise();
    }

    public static int Grown(int count)
    {
        var items = new int[1];
        Array.Resize(ref items, count * 2);
        var cells = new int[1, 2];
        Step(ref cells[0, 1]);
        return items.Length + cells[0, 1];
    }

    public static void Step(ref int number) => number++;

    public static int Asked(in Func<int, int> ask, in int first = 1, in int then = 2) => ask(first) + then;

    public static int Ask(int seed) => Asked(number => number * 2, then: unchecked(seed * 31));

    public static int Told(EmittedReading reading) => reading("4", out var number) ? number : 0;

    public static int Tell() => Told(Number) + Told((string text, out int number) => int.TryParse(text, out number));
}
