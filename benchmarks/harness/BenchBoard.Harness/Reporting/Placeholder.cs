namespace BenchBoard.Harness.Reporting;

/// <summary>
/// The one visible token every unmeasured value is written as, in the report and in the README. It is not a
/// word a person writes by accident, and the first published run replaces every occurrence of it.
/// </summary>
public static class Placeholder
{
    public const string Token = "‹pending›";
}
