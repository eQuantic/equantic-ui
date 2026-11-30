using System;

namespace eQuantic.UI.Web.Tests.Fixtures;

/// <summary>
/// A BCL enum the runtime has no union type for, held in a member, read as its number and back (#2025): the
/// twin types the value <c>any</c>, and the strict <c>tsc</c> refused the table indexed by it (TS7053), as it
/// refused the calendar's <c>(int)day</c> on #2019's branch. The hash reads the same table.
/// </summary>
public sealed class EmittedWeekday
{
    public EmittedWeekday(DayOfWeek? first) { First = first; }

    public DayOfWeek? First { get; private set; }

    public int Start => First is { } day ? (int)day : 1;

    public DayOfWeek Of(int number) => (DayOfWeek)number;

    public int Hash => First is { } day ? day.GetHashCode() : 0;
}
