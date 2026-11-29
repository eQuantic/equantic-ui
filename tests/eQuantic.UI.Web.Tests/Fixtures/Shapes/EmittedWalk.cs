using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>
/// What a twin must declare for the runtime's strict <c>tsc</c> to read it (#1991, #1992): the return of a method
/// that reaches itself, which TypeScript cannot infer (TS7023, TS7022), and an unread parameter of a lambda, an
/// anonymous method and a local function, which <c>noUnusedParameters</c> refuses (TS6133).
/// </summary>
public sealed class EmittedWalk
{
    private readonly List<EmittedWalk> _children = new();
    private int _heard;

    public EmittedWalk(int depth)
    {
        Depth = depth;
    }

    public int Depth { get; }

    public int Heard => _heard;

    public void Add(EmittedWalk child) => _children.Add(child);

    /// <summary>The first depth at or under this one that reaches <paramref name="target"/>, or -1.</summary>
    public int Landing(int target)
    {
        if (Depth == target) return Depth;
        foreach (var child in _children)
        {
            var inChild = child.Landing(target);
            if (inChild >= 0) return inChild;
        }
        return -1;
    }

    /// <summary>The deepest walk under this one, a value of the app's own type reached through itself.</summary>
    public EmittedWalk Deepest()
    {
        EmittedWalk deepest = this;
        foreach (var child in _children)
        {
            var under = child.Deepest();
            if (under.Depth > deepest.Depth) deepest = under;
        }
        return deepest;
    }

    /// <summary>A walk that may find nothing.</summary>
    public EmittedWalk? Find(int depth)
    {
        if (Depth == depth) return this;
        foreach (var child in _children)
            if (child.Find(depth) is { } found) return found;
        return null;
    }

    /// <summary>A walk that returns nothing: from a block it needs nothing said, and from an expression of no value it
    /// says so.</summary>
    public void Mark(int depth)
    {
        if (depth > 0) Mark(depth - 1);
    }

    public void Visit(EmittedWalk walk) => walk._children.ForEach(Visit);

    public async System.Threading.Tasks.Task<int> CountAsync(int n)
    {
        if (n <= 0) return 0;
        await System.Threading.Tasks.Task.Yield();
        return 1 + await CountAsync(n - 1);
    }

    public static bool IsEven(int n) => n == 0 || IsOdd(n - 1);

    public static bool IsOdd(int n) => n != 0 && IsEven(n - 1);

    public int Sum(int n)
    {
        int Add(int k) => k <= 0 ? 0 : k + Add(k - 1);
        return Add(n);
    }

    public Action<bool> Hear() => hasFocus => _heard++;

    public Action<int, string> HearBoth() => (count, label) => { _heard++; };

    public Action<bool> HearDelegate() => delegate (bool hasFocus) { _heard++; };

    public int Count(IReadOnlyList<int> values)
    {
        int Step(int total, int value) => total + 1;
        var total = 0;
        foreach (var value in values) total = Step(total, value);
        return total;
    }
}
