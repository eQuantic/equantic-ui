namespace eQuantic.Studio;

/// <summary>One event of the gallery's week: its day, and when it starts and how long it lasts, in minutes from the
/// start of the day's grid.</summary>
public sealed record WeekEvent(string Id, string Title, string Day, int Start, int Length);
