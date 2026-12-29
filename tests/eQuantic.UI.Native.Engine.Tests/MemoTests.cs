using eQuantic.UI.Components;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using eQuantic.UI.Testing;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A part of a screen kept while what it is drawn from says the same (<see cref="Memo"/>, #2288), and the table that keeps
/// its rows with one. <c>memo.spec.ts</c> and <c>table-rows.spec.ts</c> are the browser's side of it.
/// </summary>
public class MemoTests
{
    private static readonly IAppTheme Theme = PhotonTheme.Instance;

    private sealed record Order(int Id, int Quantity);

    /// <summary>Orders in a table that knows its rows, or drawn one by one in memos.</summary>
    private sealed class Orders(List<int> drawn, bool table) : StatefulComponent
    {
        private Order[] _orders = [new(1, 10), new(2, 20), new(3, 30)];

        public void Change(Func<Order[], Order[]> change) => SetState(() => _orders = change(_orders));

        private VisualNode Quantity(Order order)
        {
            drawn.Add(order.Id);
            return new Text($"{order.Id}: {order.Quantity}", TypeRole.BodyM);
        }

        public override VisualNode Build(ComponentContext context)
        {
            var orders = _orders;
            if (table)
            {
                return new Table(["Order"], [.. orders.Select(_ => (IReadOnlyList<string>)[])],
                    cellBuilder: (row, _) => Quantity(orders[row]),
                    rowKey: row => $"{orders[row].Id}", rowValue: row => orders[row]);
            }

            var column = new Column(gap: 0) { Width = SizeValue.Fill };
            foreach (var order in orders)
                column.Add(new Memo(order, () => Quantity(order)) { Key = $"{order.Id}" });
            return column;
        }
    }

    private static PhotonHost Open(VisualNode root)
    {
        var host = new PhotonHost(root, Theme, TestSettings.Light, 500, 600);
        Frame(host);
        Frame(host);
        return host;
    }

    private static RealizeResult Frame(PhotonHost host) => host.RenderFrame(new DisplayListBuilder());

    private static IEnumerable<string> Drawn(LayoutNode node) =>
        node.Children.SelectMany(Drawn).Concat(node.Source is Text text ? [text.PlainContent] : []);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AChangeOfOnePart_DrawsThatPartAlone(bool table)
    {
        var drawn = new List<int>();
        var orders = new Orders(drawn, table);
        var host = Open(orders);
        drawn.Clear();

        orders.Change(all => [all[0], all[1] with { Quantity = 21 }, all[2]]);
        var frame = Frame(host);

        drawn.Should().Equal([2], "the other two say what they said");
        Drawn(frame.Root).Where(words => words.Contains(':')).Should().Equal("1: 10", "2: 21", "3: 30");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AnotherOrder_DrawsNothingAgain(bool table)
    {
        var drawn = new List<int>();
        var orders = new Orders(drawn, table);
        var host = Open(orders);
        drawn.Clear();

        orders.Change(all => [all[2], all[0], all[1]]);
        var frame = Frame(host);

        drawn.Should().BeEmpty("each part moved with its key");
        Drawn(frame.Root).Where(words => words.Contains(':')).Should().Equal("3: 30", "1: 10", "2: 20");
    }

    [Fact]
    public void AnEqualValue_IsTheSameValue_WhateverInstanceSaysIt()
    {
        var drawn = new List<int>();
        var orders = new Orders(drawn, table: false);
        var host = Open(orders);
        drawn.Clear();

        orders.Change(all => [.. all.Select(order => new Order(order.Id, order.Quantity))]);
        Frame(host);

        drawn.Should().BeEmpty("a record is what it says");
    }

    [Fact]
    public void ATableToldWhatItsRowsAre_WritesTheMarkupOfOneThatIsNot()
    {
        static VisualNode Table(bool told) => new Table(["Order", "Quantity"], [["1", "10"], ["2", "20"]],
            rowKey: told ? row => $"{row}" : null, rowValue: told ? row => row : null);

        HtmlOf(Table(told: true)).Should().Be(HtmlOf(Table(told: false)));
    }

    private static string HtmlOf(VisualNode root)
    {
        using var tester = new ComponentTester(Theme);
        tester.Pump(root);
        return tester.Html;
    }
}
