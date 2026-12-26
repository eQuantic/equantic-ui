namespace BenchBoard.Harness.Results;

/// <summary>A line of the browser's console, with the step of the parity check it was written in.</summary>
/// <param name="Step">The step, or the segment's opening.</param>
/// <param name="Type">What wrote it: <c>log</c>, <c>warning</c>, <c>error</c>, or <c>uncaught</c> for what the page threw.</param>
/// <param name="Text">The line.</param>
public sealed record ConsoleLine(string Step, string Type, string Text);
