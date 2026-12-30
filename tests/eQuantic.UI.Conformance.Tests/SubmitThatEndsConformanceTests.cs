using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// What a form's submit answers and leaves on the form, by how it ends, is the same in a page and in .NET (#3025). A
/// cancellation showed its own sentence, "The operation was canceled.", as the form's error.
/// </summary>
public class SubmitThatEndsConformanceTests
{
    private const string Answer = "return $\"{ok}|{form.SubmitError ?? \"nothing\"}|{form.Submitting}|{changes}\";";

    private const string Form = "var form = new FormController(); form.Add(\"name\", \"Ana\"); var changes = 0; form.Changed += () => changes++; "
        + "var stop = new System.Threading.CancellationTokenSource(); ";

    [SkippableTheory]
    [InlineData("var ok = await form.SubmitAsync(async () => await Task.Yield()); ")]
    [InlineData("var ok = await form.SubmitAsync(async () => { await Task.Yield(); throw new InvalidOperationException(\"No network\"); }); ")]
    [InlineData("var ok = await form.SubmitAsync(async () => { stop.Cancel(); await Task.Yield(); stop.Token.ThrowIfCancellationRequested(); }); ")]
    [InlineData("var submit = form.SubmitAsync(async () => await Task.Delay(60000, stop.Token)); stop.Cancel(); var ok = await submit; ")]
    [InlineData("var ok = await form.SubmitAsync(async () => { await Task.Yield(); throw new OperationCanceledException(\"Stopped\"); }); ")]
    [InlineData("var ok = await form.SubmitAsync(async () => { await Task.Yield(); throw new TaskCanceledException(\"Too long\", new TimeoutException(\"5 s\")); }); ")]
    [InlineData("var ok = await form.SubmitAsync(async () => { await Task.Yield(); throw new TaskCanceledException(\"Stopped\", new InvalidOperationException(\"why\")); }); ")]
    public void ASubmitThatEnds_LeavesTheFormAsDotNetDoes(string submit)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(Form + submit + Answer);
    }
}
