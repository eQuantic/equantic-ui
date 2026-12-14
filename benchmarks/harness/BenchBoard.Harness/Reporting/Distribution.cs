namespace BenchBoard.Harness.Reporting;

/// <summary>A set of measurements and its median and p95, which is how every figure of the report is stated.</summary>
public sealed class Distribution
{
    private readonly double[] _sorted;

    public Distribution(IEnumerable<double> values) => _sorted = values.Order().ToArray();

    public int Count => _sorted.Length;

    /// <summary>The middle value; the mean of the two in the middle when the count is even. Null when there is nothing.</summary>
    public double? Median
    {
        get
        {
            if (_sorted.Length == 0) return null;
            var middle = _sorted.Length / 2;
            return _sorted.Length % 2 == 1 ? _sorted[middle] : (_sorted[middle - 1] + _sorted[middle]) / 2;
        }
    }

    /// <summary>The 95th percentile by nearest rank. Null when there is nothing.</summary>
    public double? P95 => _sorted.Length == 0 ? null : _sorted[(int)Math.Ceiling(0.95 * _sorted.Length) - 1];
}
