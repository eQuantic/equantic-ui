using System;
using System.Collections.Generic;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>Vocabulary values a target-typed <c>new(...)</c> builds (#1989): an argument, and the elements of a collection
/// expression a member's initializer sets. Each one is written by its twin's name, and imported from the runtime.</summary>
public static class EmittedTargetTyped
{
    public static float Across(Point from) => from.X;

    public static float Probe() => Across(new(0.7f, 0.35f));

    public static Text Spans() => new("x") { Spans = [new("a"), new("b", Mono: true)] };
}
