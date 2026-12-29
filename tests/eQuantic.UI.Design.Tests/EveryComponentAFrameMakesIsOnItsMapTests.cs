using eQuantic.UI.Design;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// A component a screen makes in any way C# has is drawn, and is on the frame's map with the place that made it (#3307). One
/// called through <c>?.</c> was an exception in place of a frame, and one made as <c>new T()</c> was drawn and on no map, so a
/// click on it chose what is around it.
/// <para>
/// <c>Made</c> is built by .NET alone, <c>Activator.CreateInstance</c>, wherever a call is what is asked about, so nothing in
/// the source has said where it comes from before the call does.
/// </para>
/// </summary>
public sealed class EveryComponentAFrameMakesIsOnItsMapTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("eq-made-").FullName;
    private readonly string _probe;
    private readonly DesignSession _session = Sessions.AnyPath();

    public EveryComponentAFrameMakesIsOnItsMapTests()
    {
        _probe = Path.Combine(_directory, "Probe.cs");
        File.WriteAllText(Path.Combine(_directory, "Probe.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\" />");
        File.WriteAllText(_probe, Page(""));
        _session.Initialize(_directory, AppReferences.WriteTo(_directory), generatedDir: null);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private static string Page(string body) => $$"""
        using System;
        using System.Collections.Generic;
        using eQuantic.UI.Primitives;
        using StatefulComponent = eQuantic.UI.Primitives.StatefulComponent;

        [Page("/probe")]
        public sealed class Probe : StatefulComponent
        {
            private readonly Holder? _held = new();
            private readonly Holder? _none = null;
            private readonly Func<Made>? _make = Activator.CreateInstance<Made>;
            private readonly List<Func<Made>>? _makers = [Activator.CreateInstance<Made>];
            private static VisualNode _slot = Activator.CreateInstance<Made>();

            private static ref VisualNode Slot() => ref _slot;
            private static T Of<T>() where T : VisualNode, new() => new T();
            private static T From<T, TBase>() where T : TBase, new() where TBase : Made => new T();
            private static T Any<T>() where T : new() => new T();
            private static VisualNode? Nothing() => null;

            public override VisualNode Build(ComponentContext context)
            {
                var page = new Column();
                {{body}}
                return page;
            }
        }

        public sealed class Holder
        {
            public Func<Made> Make { get; } = Activator.CreateInstance<Made>;
            public List<Func<Made>> Makers { get; } = [Activator.CreateInstance<Made>];
            public Holder Next => this;
            public VisualNode? Kept { get; set; }
            public Made Header(out int height) { height = 8; return Activator.CreateInstance<Made>(); }
            public VisualNode Around(VisualNode child) => child;
            public VisualNode this[int at] => Make();
        }

        public class Made : StatelessComponent
        {
            public override VisualNode Build(ComponentContext context) =>
                new Box(new BoxStyle { Width = SizeValue.Fixed(20), Height = SizeValue.Fixed(20), Background = context.Theme.Border });
        }
        """;

    /// <param name="body">What the page does, in one line.</param>
    /// <param name="made">What of that line made the component, as the web canvas says it: the call that stands after a guard.</param>
    [Theory]
    [InlineData("page.Add(new Made());", "new Made()")]
    [InlineData("page.Add(_make!.Invoke());", "_make!.Invoke()")]
    [InlineData("page.Add(_make?.Invoke()!);", ".Invoke()")]
    [InlineData("page.Add(_held?.Make()!);", ".Make()")]
    [InlineData("page.Add(_held?.Make.Invoke()!);", ".Make.Invoke()")]
    [InlineData("page.Add(_held?.Next.Next.Make()!);", ".Next.Next.Make()")]
    [InlineData("page.Add(_held?.Next?.Make()!);", ".Make()")]
    [InlineData("page.Add(_held?.Next!.Make()!);", ".Next!.Make()")]
    [InlineData("page.Add(_makers?[0]()!);", "[0]()")]
    [InlineData("page.Add(_held?.Makers[0]()!);", ".Makers[0]()")]
    [InlineData("page.Add(_makers?[0].Invoke()!);", "[0].Invoke()")]
    [InlineData("page.Add(_makers?[0]?.Invoke()!);", ".Invoke()")]
    [InlineData("page.Add(_none?.Make() ?? new Made());", "new Made()")]
    [InlineData("page.Add(_held?.Around(new Made())!);", "new Made()")]
    [InlineData("page.Add(_held?.Around(_make?.Invoke()!)!);", ".Invoke()")]
    [InlineData("_held?.Kept = new Made(); page.Add(_held!.Kept!);", "new Made()")]
    [InlineData("page.Add(Nothing() ?? new Made());", "new Made()")]
    public void AComponent_IsDrawnWithThePlaceThatMadeIt(string body, string made)
    {
        var (frame, origins) = Drawn(body);

        frame.Success.Should().BeTrue(frame.Reason);
        origins.Should().ContainSingle(origin => origin.Name == "Made").Which.Text.Should().Be(made);
    }

    /// <summary>Where a type parameter can only be a component, <c>new T()</c> makes one, and the place that made it is there.</summary>
    [Theory]
    [InlineData("page.Add(Of<Made>());")]
    [InlineData("page.Add(From<Made, Made>());")]
    public void AComponentMadeByItsTypeParameter_IsDrawnWithThePlaceThatMadeIt(string body)
    {
        var (frame, origins) = Drawn(body);

        frame.Success.Should().BeTrue(frame.Reason);
        origins.Should().ContainSingle(origin => origin.Name == "Made").Which.Text.Should().Be("new T()");
    }

    /// <summary>What has no one place to say is drawn all the same.</summary>
    [Theory]
    [InlineData("page.Add(_held?[0]!);")]
    [InlineData("page.Add(Any<Made>());")]
    [InlineData("page.Add(Slot()); Slot() = new Made();")]
    [InlineData("if (_held?.Header(out var height) is { } header) page.Add(new Box(new BoxStyle { Width = SizeValue.Fixed(height) }, header));")]
    [InlineData("int height; Func<VisualNode> header = () => _held?.Header(out height) is { } made ? new Box(new BoxStyle { Width = SizeValue.Fixed(height) }, made) : new Made(); page.Add(header());")]
    [InlineData("int height; VisualNode Header() => _held?.Header(out height) is { } made ? new Box(new BoxStyle { Width = SizeValue.Fixed(height) }, made) : new Made(); page.Add(Header());")]
    [InlineData("int height; if (_held?.Header(out height) is { } header) page.Add(new Box(new BoxStyle { Width = SizeValue.Fixed(height) }, header));")]
    public void AComponentWithNoPlaceToSay_IsDrawn(string body)
    {
        var (frame, origins) = Drawn(body);

        frame.Success.Should().BeTrue(frame.Reason);
        origins.Should().Contain(origin => origin.Name == "Box", "the component drew its box");
    }

    /// <summary>The page's code runs where the frame is written, and can leave something else there. The answer is a reason.</summary>
    [Fact]
    public void AMapThatIsNone_IsARefusalWithItsReason()
    {
        var (frame, _) = Drawn("page.Add(new Made()); var at = Environment.GetCommandLineArgs(); "
            + "var folder = System.IO.Path.GetDirectoryName(Array.Find(at, one => one.EndsWith(\"frame.png\", StringComparison.Ordinal)))!; "
            + "AppDomain.CurrentDomain.ProcessExit += (_, _) => System.IO.File.WriteAllText(System.IO.Path.Combine(folder, \"nodes.json\"), \"no map\");");

        frame.Success.Should().BeFalse();
        frame.Reason.Should().Be("What the renderer wrote is not a frame.");
    }

    /// <summary>The frame, and each component of its map by its name and the source that made it.</summary>
    private (NativeFrameResult Frame, List<(string Name, string Text)> Origins) Drawn(string body)
    {
        var source = Page(body);
        var frame = _session.RenderNative(_probe, source, 200, 200, "comfortable");
        var lines = source.ReplaceLineEndings("\n").Split('\n');
        return (frame, (frame.Nodes ?? []).Select(node => (node.Name, Text(node.Origin))).ToList());

        string Text(string origin)
        {
            var at = origin.Split('|')[1..].SelectMany(place => place.Split(':')).Select(int.Parse).ToArray();
            return at[0] == at[2] ? lines[at[0]][at[1]..at[3]] : "";
        }
    }
}
