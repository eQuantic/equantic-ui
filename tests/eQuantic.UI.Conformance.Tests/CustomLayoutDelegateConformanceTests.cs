using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A layout delegate an app writes in C# runs the same in the browser (#1556): eqc transpiles the app's class over
/// the runtime's <c>MultiChildLayoutDelegate</c>, and the browser's commit drives it through the same door,
/// <c>LayoutWith</c>, that Photon's layout pass does. The children are a stand-in of the app's, so what is compared
/// is the delegate's own arithmetic, the constraints it asks for, the places it gives, the size it answers and the
/// refusals it meets.
/// </summary>
public class CustomLayoutDelegateConformanceTests
{
    private const string App = """
        using System;
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;

        /// Two columns of half the room's width, each child under the shorter column.
        public sealed class Columns : MultiChildLayoutDelegate
        {
            public override Size Layout(BoxConstraints constraints)
            {
                var column = constraints.MaxWidth / 2;
                var heights = new float[2];
                for (var i = 0; i < 4; i++)
                {
                    var into = heights[0] <= heights[1] ? 0 : 1;
                    var child = LayoutChild(i, new BoxConstraints(column, column, 0, float.PositiveInfinity));
                    PositionChild(i, new Point(into * column, heights[into]));
                    heights[into] += child.Height;
                }
                return new Size(constraints.MaxWidth, MathF.Max(heights[0], heights[1]));
            }
        }

        public sealed class Twice : MultiChildLayoutDelegate
        {
            public override void PerformLayout(Size size)
            {
                LayoutChild(0, BoxConstraints.Loose(size));
                LayoutChild(0, BoxConstraints.Loose(size));
            }
        }

        public sealed class LeftOut : MultiChildLayoutDelegate
        {
            public override void PerformLayout(Size size) => LayoutChild(0, BoxConstraints.Loose(size));
        }

        /// The children a delegate is bound to: each answers a height by its id, and says what it was asked.
        public sealed class Children : ILayoutChildren
        {
            public List<string> Log { get; } = [];
            public bool Has(object id) => true;
            public Size Layout(object id, BoxConstraints constraints)
            {
                Log.Add("layout " + id + " " + constraints.MinWidth + ".." + constraints.MaxWidth);
                return new Size(constraints.MaxWidth, 10 + 20 * (int)id);
            }
            public void Position(object id, Point offset) => Log.Add("at " + id + " " + offset.X + "," + offset.Y);
        }
        """;

    private static readonly (string Name, string Statements)[] Cases =
    [
        ("a delegate lays out and places its children",
            "var children = new Children(); "
            + "var size = new Columns().LayoutWith(children, new BoxConstraints(0, 320, 0, float.PositiveInfinity), [0, 1, 2, 3]); "
            + "return string.Join(\"|\", children.Log) + \"|\" + size.Width + \"x\" + size.Height;"),
        ("a child laid out twice is refused",
            "try { new Twice().LayoutWith(new Children(), new BoxConstraints(0, 100, 0, 100), [0]); return \"ran\"; } "
            + "catch (InvalidOperationException e) { return e.Message; }"),
        ("a child left out is refused",
            "try { new LeftOut().LayoutWith(new Children(), new BoxConstraints(0, 100, 0, 100), [0, 1]); return \"ran\"; } "
            + "catch (InvalidOperationException e) { return e.Message; }"),
        ("an infinite size on an unbounded axis is refused",
            "try { new LeftOut().LayoutWith(new Children(), new BoxConstraints(0, 100, 0, float.PositiveInfinity), [0]); return \"ran\"; } "
            + "catch (InvalidOperationException e) { return e.Message; }"),
    ];

    [SkippableTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void AnAppsLayoutDelegate_RunsAsItDoesInDotNet(bool typeAnnotations) =>
        ModuleGraph.AssertSameAsDotNet(App, typeAnnotations, Cases);
}
