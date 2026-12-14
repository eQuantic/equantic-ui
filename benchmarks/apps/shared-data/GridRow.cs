namespace BenchBoard.Data;

/// <summary>One row of the grid on <c>/grid</c>. The total is derived, so an edit of the quantity recalculates it.</summary>
public sealed record GridRow(int Id, string Name, string Region, int Qty, int Price)
{
    public int Total => Qty * Price;

    /// <summary>The same row with another quantity.</summary>
    public GridRow WithQty(int qty) => new(Id, Name, Region, qty, Price);
}
