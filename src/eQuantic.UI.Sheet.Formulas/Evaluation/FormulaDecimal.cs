using System.Globalization;

namespace eQuantic.UI.Sheet.Formulas;

/// <summary>
/// A number as Excel rounds it (#989): by the fifteen significant digits it shows, not by the binary double it is kept
/// as. <c>2.675</c> is kept as 2.67499999999999982236431605997495353221893310546875 and rounding that gives 2.67; Excel
/// rounds the text <c>2.675</c> and gives 2.68, and 1.01 for 1.005. So the number is written with
/// <c>ToString("G15")</c>, read as a <see cref="decimal"/>, rounded there, and read back as a double. A number outside
/// what a decimal holds (below 1e-27, or from 1e28 up) is rounded as the double it is. <c>INT</c> takes the number as it
/// shows too: <c>0.29*100</c> is 28.999999999999996 as a double and 29 as Excel shows it, so its <c>INT</c> is 29.
/// </summary>
internal sealed class FormulaDecimal
{
    private readonly double _number;

    public FormulaDecimal(double number) => _number = number;

    /// <summary>Rounded to <paramref name="digits"/> places, a negative count rounding to tens, hundreds and so on, a half
    /// going away from zero: <c>ROUND</c>. The count is truncated to a whole number, as Excel truncates it.</summary>
    public double Round(double digits) => Apply(digits, MidpointRounding.AwayFromZero);

    /// <summary>Rounded to <paramref name="digits"/> places, away from zero whatever follows: <c>ROUNDUP</c>.</summary>
    public double RoundUp(double digits) =>
        Apply(digits, _number < 0 ? MidpointRounding.ToNegativeInfinity : MidpointRounding.ToPositiveInfinity);

    /// <summary>Rounded to <paramref name="digits"/> places, toward zero whatever follows: <c>ROUNDDOWN</c>.</summary>
    public double RoundDown(double digits) => Apply(digits, MidpointRounding.ToZero);

    /// <summary>Rounded down to a whole number, toward minus infinity whatever follows: <c>INT</c>.</summary>
    public double Floor() => Math.Floor(Shown());

    /// <summary>The number as its fifteen significant digits show it.</summary>
    private double Shown()
    {
        if (double.IsNaN(_number) || double.IsInfinity(_number)) return _number;
        return double.Parse(_number.ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private double Apply(double digits, MidpointRounding mode)
    {
        if (_number == 0) return 0;
        var places = (int)Math.Max(-308, Math.Min(308, Math.Truncate(digits)));
        var size = Math.Abs(_number);
        if (size < 1e28 && size >= 1e-27 && places >= -27 && places <= 27) return ByDecimal(places, mode);
        return ByDouble(places, mode);
    }

    private double ByDecimal(int places, MidpointRounding mode)
    {
        var read = decimal.Parse(_number.ToString("G15", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture);
        if (places >= 0) return (double)Math.Round(read, places, mode);
        var scale = 1m;
        for (var i = 0; i < -places; i++) scale *= 10m;
        return (double)(Math.Round(read / scale, 0, mode) * scale);
    }

    private double ByDouble(int places, MidpointRounding mode)
    {
        var scale = Math.Pow(10, places);
        var scaled = _number * scale;
        if (double.IsInfinity(scaled)) return _number;
        return Math.Round(scaled, 0, mode) / scale;
    }
}
