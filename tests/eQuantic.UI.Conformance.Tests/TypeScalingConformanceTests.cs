using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A type style grows with the person's text size in the browser as it grows in .NET, in each of the three forms the
/// vocabulary states (#343): a component builds the style, and the three scaled values it asks of it at four factors are
/// the same text on both sides, executed. The numbers are singles, each operation rounded as C# rounds it, and no step.
/// </summary>
public class TypeScalingConformanceTests
{
    /// <summary>The size, the line box and the tracking of <c>style</c> at each of four text sizes, written as text.</summary>
    private const string Ask =
        " var text = \"\"; foreach (var factor in new float[] { 0.2f, 1.15f, 1.237f, 3f }) { var scale = TypeScale.Proportional(factor); "
        + "text += style.ScaledSize(scale) + \",\" + style.ScaledLineHeight(scale) + \",\" + style.ScaledTracking(scale) + \";\"; } return text;";

    [SkippableTheory]
    // The platform's own curve, what a style that states nothing has.
    [InlineData("var style = TypeStyle.OfSize(16, FontWeight.Regular, 0.5f, TypeScaling.Platform);" + Ask)]
    // A linear growth up to a ceiling, and with none, and one that does not grow.
    [InlineData("var style = new TypeStyle(13, 16.5f, FontWeight.Regular, 0.25f, TypeScaling.Linear(1, 1.3f));" + Ask)]
    [InlineData("var style = new TypeStyle(34, 40, FontWeight.ExtraBold, -0.4f, TypeScaling.Linear(0.3f, 1.15f));" + Ask)]
    [InlineData("var style = new TypeStyle(17, 24, FontWeight.Regular, 0f, TypeScaling.Linear(0.8f));" + Ask)]
    [InlineData("var style = new TypeStyle(12, 16, FontWeight.Regular, 0.2f, TypeScaling.Fixed);" + Ask)]
    // A table of stops, Apple's Body in part: between two stops and past both ends.
    [InlineData("var style = new TypeStyle(16, 20, FontWeight.Regular, 0.1f, TypeScaling.Stops(new TypeStop(0.5f, 10, 12), new TypeStop(1, 16, 20), new TypeStop(2, 24, 28)));" + Ask)]
    [InlineData("var style = new TypeStyle(17, 22, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(14f / 17, 14, 19), new TypeStop(1, 17, 22), new TypeStop(19f / 17, 19, 24), new TypeStop(53f / 17, 53, 62)));" + Ask)]
    // A style built by its table, and one whose size changes.
    [InlineData("var style = TypeStyle.OfSize(1, FontWeight.Medium, 0.1f, TypeScaling.Platform).WithStops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36));" + Ask)]
    [InlineData("var style = new TypeStyle(17, 22, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36))).WithSize(34);" + Ask)]
    // Caption 2's flat rows resized: every stop rounds as the one at 1 does, and the stops of the style's own size are the new one.
    [InlineData("var style = new TypeStyle(11, 13, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(14f / 17, 11, 13), new TypeStop(15f / 17, 11, 13), new TypeStop(16f / 17, 11, 13), new TypeStop(1, 11, 13), new TypeStop(19f / 17, 13, 18), new TypeStop(21f / 17, 15, 20), new TypeStop(53f / 17, 40, 48))).WithSize(12f);" + Ask)]
    [InlineData("var style = new TypeStyle(11, 13, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(14f / 17, 11, 13), new TypeStop(15f / 17, 11, 13), new TypeStop(16f / 17, 11, 13), new TypeStop(1, 11, 13), new TypeStop(19f / 17, 13, 18), new TypeStop(21f / 17, 15, 20), new TypeStop(53f / 17, 40, 48))).WithSize(14f);" + Ask)]
    [InlineData("var style = new TypeStyle(11, 13, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(14f / 17, 11, 13), new TypeStop(15f / 17, 11, 13), new TypeStop(16f / 17, 11, 13), new TypeStop(1, 11, 13), new TypeStop(19f / 17, 13, 18), new TypeStop(21f / 17, 15, 20), new TypeStop(53f / 17, 40, 48))).WithSize(15f);" + Ask)]
    [InlineData("var style = new TypeStyle(11, 13, FontWeight.Regular, 0f, TypeScaling.Stops(new TypeStop(14f / 17, 11, 13), new TypeStop(15f / 17, 11, 13), new TypeStop(16f / 17, 11, 13), new TypeStop(1, 11, 13), new TypeStop(19f / 17, 13, 18), new TypeStop(21f / 17, 15, 20), new TypeStop(53f / 17, 40, 48))).WithSize(20f);" + Ask)]
    public void AScaledStyleIsTheSizeDotNetSets(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }

    [SkippableTheory]
    // What a component reads of the style it built, and of the type scale it is handed.
    [InlineData("var style = new TypeStyle(13.6f, 16.4f, FontWeight.Regular, 0, TypeScaling.Stops(new TypeStop(1, 13.6f, 16.4f), new TypeStop(2, 20, 24))); return style.ScaledSize(TypeScale.Proportional(1)) + \",\" + style.ScaledLineHeight(TypeScale.Proportional(1)) + \",\" + style.Scaling.Table![0].Size;")]
    [InlineData("var style = new TypeStyle(13, 18, FontWeight.SemiBold, 0, TypeScaling.Linear(1, 1.3f)); return style.Scaling.Kind + \",\" + style.Scaling.Growth + \",\" + style.Scaling.Ceiling;")]
    [InlineData("var style = TypeStyle.OfSize(16, FontWeight.Regular, 0f, TypeScaling.Platform); return style.Scaling.Kind + \",\" + style.Scaling.Growth;")]
    [InlineData("var scaling = TypeScaling.Stops(new TypeStop(1, 17, 22), new TypeStop(2, 30, 36)); return scaling.Kind + \",\" + scaling.Table!.Count + \",\" + scaling.Table[1].Size;")]
    [InlineData("return TypeScale.Proportional(1.3f).Factor + \",\" + TypeScale.None.Factor + \",\" + TypeScale.Proportional(1.5f).SizeOf(16);")]
    // The platform's function: Android's answer at one font scale, which no factor says.
    [InlineData("var scale = TypeScale.OfPlatform(1.3f, size => size == 14 ? 18.8f : size == 45 ? 45f : size * 1.3f); var small = new TypeStyle(14, 20, FontWeight.Regular, 0.25f, TypeScaling.Platform); var display = new TypeStyle(45, 52, FontWeight.Regular, 0f, TypeScaling.Platform); return small.ScaledSize(scale) + \",\" + small.ScaledLineHeight(scale) + \",\" + display.ScaledSize(scale) + \",\" + display.ScaledLineHeight(scale);")]
    // A size that follows the window, grown at its two ends.
    [InlineData("var style = TypeStyle.OfSize(40, FontWeight.Bold, 0f, TypeScaling.Platform).WithFluidSize(34, 4.2f, 54); var text = \"\"; foreach (var window in new float[] { 400f, 1500f, 2400f }) { var drawn = style.AtWindow(window, TypeScale.Proportional(1.5f)); text += drawn.Size + \",\" + drawn.LineHeight + \";\"; } return text;")]
    public void WhatAComponentReadsOfAScalingIsWhatDotNetReads(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements);
    }
}
