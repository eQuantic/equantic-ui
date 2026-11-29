using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>Vocabulary values a target-typed <c>new(...)</c> builds (#1989): an argument of a vocabulary member, and the
/// elements of a collection expression a member's initializer sets. The shape never names <c>Point</c> or <c>TextRun</c>
/// itself, so each one is imported from the runtime only because its construction registers it.</summary>
public static class EmittedTargetTyped
{
    public static bool Probe() => new Rect(0, 0, 1, 1).Contains(new(0.7f, 0.35f));

    public static Text Spans() => new("x") { Spans = [new("a"), new("b", Mono: true)] };
}
