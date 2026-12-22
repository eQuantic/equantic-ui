using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// The right side of <c>??</c> converts to the type of the left, as C# applies it: a phrase a developer may leave null
/// and the SDK's own string default (#1613). The consent card draws <c>accept ?? SdkStrings.AcceptCookies</c>, a
/// <c>VisualNode?</c> over a <c>string</c>, so the string's conversion to a node must reach the twin on that side as it
/// does everywhere else a bound conversion stands, and the left side, when given, must win untouched.
/// </summary>
public class NullCoalescedConversionConformanceTests
{
    private const string Types = """
        public record Phrase(string Words)
        {
            [return: System.Diagnostics.CodeAnalysis.NotNullIfNotNull("text")]
            public static implicit operator Phrase?(string? text) => text is null ? null : new Phrase(text);
        }
        """;

    [SkippableTheory]
    [InlineData("Phrase? x = null; return (x ?? \"default\").Words;")]                                                    // default
    [InlineData("Phrase? x = new Phrase(\"given\"); return (x ?? \"default\").Words;")]                                      // given
    [InlineData("string fallback = \"default\"; Phrase? x = null; return (x ?? fallback).Words;")]                          // default — a variable, as a property is
    [InlineData("string fallback = \"default\"; Phrase? x = \"given\"; return (x ?? fallback).Words;")]                     // given — the left converted at its own declaration
    [InlineData("Phrase? x = null; Phrase y = x ?? \"default\"; return y.Words;")]                                           // default — an initializer
    [InlineData("string fallback = \"default\"; Phrase? x = null; return string.Concat((x ?? fallback).Words, \"!\");")]     // default!
    public void TheRightSideOfACoalesceConvertsToTheLeftsType(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements, Types);
    }
}
