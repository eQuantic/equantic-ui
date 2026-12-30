using eQuantic.UI.Conformance.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>What the harness every suite of whole modules is built on notices of an answer.</summary>
public class ModuleGraphTests
{
    /// <summary>A promise is an answer of its own, unless C# answered a task: it is what the app would show.</summary>
    [SkippableFact]
    public void APromise_IsTheAnswerOnlyWhereCSharpHandsBackATask()
    {
        JsExecutor.RequireBun();

        var asked = JsExecutor.Run(ModuleGraph.Driver(
        [
            ("5", false),
            ("Promise.resolve(5)", false),
            ("(async () => { throw new Error(); })()", false),
            ("undefined", false),
            ("Promise.resolve(5)", true),
            ("(async () => { throw new Error(); })()", true),
            ("(() => { throw new Error(); })()", false),
        ]));

        asked.Trim().Should().Be("""[5,"a promise","a promise",null,5,"threw","threw"]""");
    }
}
