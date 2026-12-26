using System.Collections.Generic;
using System.Linq;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class that holds its own kind, whose method runs on each of them, on <see cref="CrossingKeptPage"/>.</summary>
public sealed class CrossingComment
{
    public string Text { get; set; } = "";

    public List<CrossingComment> Replies { get; set; } = [];

    public int Count() => 1 + Replies.Sum(reply => reply.Count());
}
