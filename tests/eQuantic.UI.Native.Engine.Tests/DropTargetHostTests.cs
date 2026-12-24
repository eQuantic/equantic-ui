using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Files carried over a Photon window and dropped on a <see cref="DropTarget"/> (#1216), driven through the host as
/// a shell drives it. Each rule is one the browser's half (<c>dom/file-drop.ts</c>) keeps: every target under the
/// files is over them, an outer one too; the innermost takes the drop; a disabled one refuses it, and none around it
/// takes it instead.
/// </summary>
public class DropTargetHostTests
{
    private sealed class File(string name) : PickedFile(name, "text/plain", 1)
    {
        public override ValueTask<byte[]> ReadAllBytesAsync(CancellationToken cancellationToken = default) => new([1]);
        public override ValueTask<string> ReadAllTextAsync(CancellationToken cancellationToken = default) => new("x");
    }

    private sealed class Areas : StatefulComponent
    {
        public List<(string Area, string File)> Dropped { get; } = [];
        public List<(string Area, bool Over)> Over { get; } = [];
        public bool InnerEnabled { get; set; } = true;

        public override VisualNode Build(ComponentContext context)
        {
            var column = new Column(gap: 8);
            column.Add(Area("first", new Box(new BoxStyle { Width = 300, Height = 40 }), enabled: true));
            // A target inside a target.
            column.Add(Area("outer",
                new Box(new BoxStyle { Width = 300, Height = 80 },
                    Area("inner", new Box(new BoxStyle { Width = 100, Height = 30 }), InnerEnabled)),
                enabled: true));
            return column;
        }

        private DropTarget Area(string name, VisualNode child, bool enabled) =>
            new(child, files => Dropped.AddRange(files.Select(file => (name, file.Name))))
            {
                OnDragOverChanged = over => Over.Add((name, over)),
                Enabled = enabled,
            };
    }

    private static (PhotonHost Host, Areas Page) Open(Areas? page = null)
    {
        page ??= new Areas();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        return (host, page);
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    /// <summary>The box of the target at <paramref name="index"/> in tree order: first, outer, inner.</summary>
    private static Rect Target(PhotonHost host, int index) =>
        Walk(host.LastFrame!.Root).Where(n => n.Source is DropTarget).ElementAt(index).Bounds;

    private static Point Inside(Rect box) => new(box.X + 4, box.Y + 4);

    [Fact]
    public void FilesDroppedOnATarget_AreTakenByIt()
    {
        var (host, page) = Open();

        host.DropFiles(Inside(Target(host, 0)), [new File("a.txt"), new File("b.txt")]).Should().BeTrue();

        page.Dropped.Should().Equal(("first", "a.txt"), ("first", "b.txt"));
    }

    [Fact]
    public void WhereNoTargetIs_TheDropIsNobodys()
    {
        var (host, page) = Open();

        host.DragFilesOver(new Point(390, 390)).Should().BeFalse("the shell shows the person the files are refused there");
        host.DropFiles(new Point(390, 390), [new File("a.txt")]).Should().BeFalse();
        page.Dropped.Should().BeEmpty();
        page.Over.Should().BeEmpty();
    }

    [Fact]
    public void TheInnermostTarget_TakesTheDrop_AndTheOneAroundItDoesNot()
    {
        var (host, page) = Open();

        host.DropFiles(Inside(Target(host, 2)), [new File("a.txt")]).Should().BeTrue();

        page.Dropped.Should().Equal(("inner", "a.txt"));
    }

    [Fact]
    public void EveryTargetUnderTheFiles_IsOver_OnceEachWay()
    {
        var (host, page) = Open();
        var inner = Target(host, 2);

        host.DragFilesOver(Inside(inner)).Should().BeTrue();
        host.DragFilesOver(new Point(inner.X + 6, inner.Y + 6));   // a move inside: nothing new to tell
        page.Over.Should().Equal(("outer", true), ("inner", true));

        var outer = Target(host, 1);
        host.DragFilesOver(new Point(outer.X + outer.Width - 4, outer.Y + outer.Height - 4));
        page.Over.Should().Equal(("outer", true), ("inner", true), ("inner", false));

        host.DragFilesLeft();
        page.Over.Should().Equal(("outer", true), ("inner", true), ("inner", false), ("outer", false));
    }

    [Fact]
    public void ADrop_EndsOverForEveryTarget()
    {
        var (host, page) = Open();
        var inner = Inside(Target(host, 2));

        host.DragFilesOver(inner);
        host.DropFiles(inner, [new File("a.txt")]);

        page.Over.Should().Equal(("outer", true), ("inner", true), ("outer", false), ("inner", false));
    }

    [Fact]
    public void ADisabledTarget_RefusesTheDrop_AndNoTargetAroundItTakesIt()
    {
        var (host, page) = Open(new Areas { InnerEnabled = false });
        var inner = Inside(Target(host, 2));

        host.DragFilesOver(inner).Should().BeFalse("the innermost target there refuses files");
        page.Over.Should().Equal(("outer", true), ("inner", true));
        host.DropFiles(inner, [new File("a.txt")]).Should().BeFalse();

        page.Dropped.Should().BeEmpty();
    }

    [Fact]
    public void AnEmptyDrop_IsTakenByNone()
    {
        var (host, page) = Open();

        host.DropFiles(Inside(Target(host, 0)), []).Should().BeFalse();

        page.Dropped.Should().BeEmpty();
    }

    /// <summary>A target 300 by 200 with a box of its own at its top, and <paramref name="over"/>, 300 by 100, on its lower
    /// half.</summary>
    private sealed class Covered(VisualNode over) : StatefulComponent
    {
        public List<string> Dropped { get; } = [];
        public List<bool> Over { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            var held = new Box(new BoxStyle { Width = 300, Height = 200 },
                new Box(new BoxStyle { Width = 300, Height = 100, Background = context.Theme.Surface }));
            var page = new Stack { Width = 300, Height = 200 };
            page.Add(new DropTarget(held, files => Dropped.AddRange(files.Select(file => file.Name))) { OnDragOverChanged = Over.Add });
            page.Add(new Positioned(over, top: 100, start: 0));
            return page;
        }
    }

    private static Covered DropOn(VisualNode over, float y)
    {
        var page = new Covered(over);
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);
        host.DragFilesOver(new Point(20, y));
        host.DropFiles(new Point(20, y), [new File("a.txt")]);
        return page;
    }

    private static Box Half(ColorToken? fill) => new(new BoxStyle { Width = 300, Height = 100, Background = fill });

    [Fact]
    public void ATargetUnderSomethingElse_HearsNothingOfTheFiles_AsInABrowser()
    {
        // #2834: the browser sends the drag to what is in front.
        var covered = DropOn(Half(PhotonTheme.Instance.Surface), 150);

        covered.Dropped.Should().BeEmpty();
        covered.Over.Should().BeEmpty();
    }

    [Fact]
    public void ATargetUnderABoxThatDrawsNothing_OrBesideWhatStandsOverIt_TakesThem()
    {
        DropOn(Half(null), 150).Dropped.Should().Equal("a.txt");
        DropOn(Half(PhotonTheme.Instance.Surface), 50).Dropped.Should().Equal(["a.txt"], "over the box it holds itself");
    }

    /// <summary>A target 100 by 100 turned 45° about (150, 150): a diamond that reaches 70 from its centre along each axis,
    /// in a box that holds its corners.</summary>
    private sealed class Turned : StatefulComponent
    {
        public List<string> Dropped { get; } = [];

        public override VisualNode Build(ComponentContext context)
        {
            var page = new Stack { Width = 300, Height = 300 };
            page.Add(new Positioned(new Box(new BoxStyle { Width = 100, Height = 100, Transform = Transform2D.Rotate(45) },
                new DropTarget(new Box(new BoxStyle { Width = 100, Height = 100 }),
                    files => Dropped.AddRange(files.Select(file => file.Name)))), top: 100, start: 100));
            return page;
        }
    }

    [Theory]
    [InlineData(150f, 90f, true)]
    [InlineData(90f, 90f, false)]
    public void ATurnedTarget_TakesTheFilesInItsShape_AndNotInTheCornersOfTheBoxAroundIt(float x, float y, bool takes)
    {
        var page = new Turned();
        var host = new PhotonHost(page, PhotonTheme.Instance, TestSettings.Light, 400, 400);
        host.RenderFrame(new DisplayListBuilder(), 0);
        host.RenderFrame(new DisplayListBuilder(), 16);

        host.DropFiles(new Point(x, y), [new File("a.txt")]);

        page.Dropped.Should().Equal(takes ? ["a.txt"] : []);
    }
}
