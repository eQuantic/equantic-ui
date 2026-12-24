namespace eQuantic.UI.Web;

/// <summary>How a merge read an element it hid (<see cref="MergedReading"/>, TS twin: <c>MergeRead</c>).</summary>
internal enum MergeRead
{
    /// <summary>One part, whose id says all it holds.</summary>
    Whole,

    /// <summary>A container its author named, whose id says its label and whose words follow.</summary>
    Named,

    /// <summary>A container that says nothing but the words it holds.</summary>
    Into,
}
