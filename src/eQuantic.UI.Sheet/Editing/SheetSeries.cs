using System.Globalization;

namespace eQuantic.UI.Sheet;

/// <summary>
/// What a fill continues one line of its source with (#987), as Excel's fill handle does: numbers by the step of
/// their linear trend, dates by theirs, one date by a day and one time of day by an hour, a weekday's or a month's name, written in full or short
/// as the culture writes it alone, by the names after it, a text ending in a number by that number counting on, and
/// anything else by copying it. One number is copied; the copy and the series swap when the person asks for the
/// other. Positions count from the line's first cell, so a fill up or to the left asks for the ones before it.
/// </summary>
public sealed class SheetSeries
{
    private readonly List<string> _inputs;
    private readonly SheetValueReader _reader;
    private readonly int _kind;
    private readonly double _start;
    private readonly double _step;
    private readonly string[]? _names;
    private readonly string _prefix = "";
    private readonly int _digits;
    private readonly string _case = "";
    private readonly bool _dotless;
    private readonly bool _percent;
    private readonly bool _time;

    // What the line continues as. Constants rather than a nested enum: a nested private enum's twin names a type
    // no generator writes (#2203).
    private const int CopyLine = 0;
    private const int NumberLine = 1;
    private const int DateLine = 2;
    private const int NameLine = 3;
    private const int NumberedLine = 4;

    /// <summary>A line of <paramref name="inputs"/> and their <paramref name="values"/>, in order along the fill;
    /// <paramref name="series"/> is what the fill does by default, and false asks for the other.</summary>
    public SheetSeries(IReadOnlyList<string> inputs, IReadOnlyList<SheetValue> values, SheetValueReader reader, bool series = true)
    {
        _inputs = new List<string>(inputs);
        _kind = CopyLine;
        _reader = reader;
        var count = values.Count;
        if (count == 0) return;

        var numbers = true;
        var dates = true;
        foreach (var value in values)
        {
            if (value.Kind != SheetValueKind.Number) numbers = false;
            if (value.Kind != SheetValueKind.Date) dates = false;
        }
        if (numbers || dates)
        {
            // One number is copied and one date counts on, as Excel; the other asks for the opposite.
            var counts = count > 1 || dates;
            if (counts != series) return;
            var points = new List<double>();
            foreach (var value in values) points.Add(value.Number);
            var time = dates;
            foreach (var value in values) time = time && value.Number >= 0 && value.Number < 1;
            _time = time;
            // One time of day counts on by the hour, as Excel's does; one date by the day; one number by one.
            (_start, _step) = Trend(points, _time ? 1.0 / 24 : 1);
            _kind = numbers ? NumberLine : DateLine;
            var percent = numbers;
            foreach (var input in inputs) percent = percent && input.Trim().EndsWith('%');
            _percent = percent;
            return;
        }
        if (!series) return;

        foreach (var picture in new[] { "dddd", "ddd", "MMMM", "MMM" })
        {
            var names = Names(picture);
            var at = new List<int>();
            foreach (var input in inputs)
            {
                var index = IndexOf(names, input.Trim());
                if (index < 0) break;
                at.Add(index);
            }
            if (at.Count != count) continue;
            // Names that do not step evenly are no series, and are copied.
            var step = count > 1 ? Mod(at[1] - at[0], names.Length) : 1;
            for (var i = 2; i < count; i++)
                if (Mod(at[i] - at[i - 1], names.Length) != step) return;
            _names = names;
            _kind = NameLine;
            _start = at[0];
            _step = step;
            _case = CaseOf(inputs);
            var dotless = true;
            foreach (var input in inputs) dotless = dotless && !input.Trim().EndsWith('.');
            _dotless = dotless;
            return;
        }

        var prefix = "";
        var found = new List<double>();
        for (var i = 0; i < count; i++)
        {
            if (values[i].Kind != SheetValueKind.Text || !SplitNumber(inputs[i], out var head, out var tail)) return;
            if (i == 0) prefix = head;
            else if (head != prefix) return;
            // A number written with leading zeros keeps its width (Item 007, Item 008); one without keeps none
            // (Item 10 counts back to Item 9).
            if (i == 0 && tail.Length > 1 && tail[0] == '0') _digits = tail.Length;
            found.Add(double.Parse(tail, CultureInfo.InvariantCulture));
        }
        (_start, _step) = Trend(found, 1);
        _step = Math.Round(_step);
        _prefix = prefix;
        _kind = NumberedLine;
    }

    /// <summary>The input at <paramref name="position"/> along the line: the source's own cells at 0 to its length
    /// less one, the cells after it beyond, and the cells before it below 0.</summary>
    public string At(int position)
    {
        switch (_kind)
        {
            case NumberLine:
            {
                var number = _start + _step * position;
                return _percent
                    ? (number * 100).ToString("G15", CultureInfo.CurrentCulture) + "%"
                    : _reader.Write(SheetValue.FromNumber(number));
            }
            case DateLine:
            {
                var serial = _start + _step * position;
                // A whole day stays a date and a time stays a time, whatever a step of a fraction leaves. A serial a hair
                // below a whole day wraps to 1.0, which is the day after: the time of day it means is midnight.
                if (_time)
                {
                    serial -= Math.Floor(serial);
                    if (serial >= 1) serial = 0;
                }
                // Past the calendar's ends there is no day to write, and the series goes on as the number it is. Below the
                // first day a serial is a time, which only a series of times counts in.
                var date = SheetValue.FromSerial(serial);
                return _reader.Write(date.IsInCalendar && (_time || serial >= 1) ? date : SheetValue.FromNumber(serial));
            }
            case NameLine:
            {
                var names = _names!;
                var name = names[Mod((int)(_start + _step * position), names.Length)];
                // A short name written without the point its culture ends it with continues without one: jan, fev.
                if (_dotless && name.EndsWith('.')) name = name.Substring(0, name.Length - 1);
                return _case == "upper" ? name.ToUpper(CultureInfo.CurrentCulture)
                    : _case == "lower" ? name.ToLower(CultureInfo.CurrentCulture)
                    : name;
            }
            case NumberedLine:
            {
                // Excel counts a text's number back through zero by its size: Item 1, Item 0, Item 1, Item 2.
                var number = (long)Math.Abs(Math.Round(_start + _step * position));
                return _prefix + number.ToString(CultureInfo.InvariantCulture).PadLeft(_digits, '0');
            }
            default:
                return _inputs.Count == 0 ? "" : _inputs[Mod(position, _inputs.Count)];
        }
    }

    /// <summary>Where the least-squares line through <paramref name="points"/>, at positions 0, 1, 2…, starts, and its
    /// step: the difference of two, and Excel's best fit for more. One point steps by <paramref name="single"/>.</summary>
    private static (double Start, double Step) Trend(List<double> points, double single)
    {
        var count = points.Count;
        if (count == 1) return (points[0], single);
        var meanX = (count - 1) / 2.0;
        var meanY = 0.0;
        foreach (var point in points) meanY += point;
        meanY /= count;
        var across = 0.0;
        var spread = 0.0;
        for (var i = 0; i < count; i++)
        {
            across += (i - meanX) * (points[i] - meanY);
            spread += (i - meanX) * (i - meanX);
        }
        var step = across / spread;
        return (meanY - step * meanX, step);
    }

    /// <summary>The culture's names of the week's days from Sunday, or of the year's months, as the date
    /// <paramref name="picture"/> writes them alone: what the browser's twin writes as .NET does, where the culture's
    /// name lists themselves do not cross.</summary>
    private static string[] Names(string picture)
    {
        var names = new List<string>();
        var days = picture.StartsWith('d');
        for (var i = 0; i < (days ? 7 : 12); i++)
        {
            // The first of January 2023 was a Sunday.
            var date = days ? new DateTime(2023, 1, 1 + i) : new DateTime(2023, 1 + i, 1);
            names.Add(date.ToString(picture, CultureInfo.CurrentCulture));
        }
        return names.ToArray();
    }

    /// <summary>Where <paramref name="text"/> stands in <paramref name="names"/>, in any case and with or without the
    /// point a culture ends a short name with; −1 when it is none of them.</summary>
    private static int IndexOf(string[] names, string text)
    {
        for (var i = 0; i < names.Length; i++)
        {
            var name = names[i];
            if (string.Equals(name, text, StringComparison.CurrentCultureIgnoreCase)) return i;
            if (name.EndsWith('.') && string.Equals(name.Substring(0, name.Length - 1), text, StringComparison.CurrentCultureIgnoreCase))
                return i;
        }
        return -1;
    }

    /// <summary>Whether every input is written in capitals ("upper"), in small letters ("lower") or as the culture
    /// writes the name ("").</summary>
    private static string CaseOf(IReadOnlyList<string> inputs)
    {
        var upper = true;
        var lower = true;
        foreach (var input in inputs)
        {
            if (input != input.ToUpper(CultureInfo.CurrentCulture)) upper = false;
            if (input != input.ToLower(CultureInfo.CurrentCulture)) lower = false;
        }
        return upper ? "upper" : lower ? "lower" : "";
    }

    /// <summary>A text cut before the digits it ends with: <c>Item 12</c> is <c>Item </c> and <c>12</c>.</summary>
    private static bool SplitNumber(string input, out string head, out string tail)
    {
        var end = input.Length;
        var start = end;
        while (start > 0 && input[start - 1] >= '0' && input[start - 1] <= '9') start--;
        head = input.Substring(0, start);
        tail = input.Substring(start);
        return tail.Length > 0 && tail.Length <= 15 && head.Length > 0;
    }

    private static int Mod(int value, int size) => ((value % size) + size) % size;
}
