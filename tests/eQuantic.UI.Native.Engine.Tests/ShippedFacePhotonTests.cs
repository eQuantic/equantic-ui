using eQuantic.UI.Native.Framework;
using eQuantic.UI.Native.Shell.Apple;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A face the app ships, set by CoreText on a Mac that never installed it (#1055): the shell
/// registers the family's files the first time text asks for it, read from the assembly they are
/// embedded in, and the text measures as that face does. The face is the tests' own (TestFont):
/// every glyph one em wide, which no installed face is, so the width says which face set the text.
/// </summary>
public class ShippedFacePhotonTests
{
    private const string Assembly = "eQuantic.UI.Native.Engine.Tests";

    private static readonly FontFamily TestFace = new("eQuantic Test Face",
        new FontFile(Assembly, "eQuantic.UI.Fonts/TestFace-Regular.ttf", 400, 400),
        new FontFile(Assembly, "eQuantic.UI.Fonts/TestFace-Italic.ttf", 400, 400, Italic: true));

    private static readonly TypeStyle Body = new(17, 22, FontWeight.Regular, 0, TypeScaling.Linear(1, 1.4f));

    public ShippedFacePhotonTests() => FaceResolution.Clear();

    [MacFact]
    public void AFaceTheAppShips_MeasuresAsThatFace_AndNothingIsReported()
    {
        var shipped = new CoreTextService().Measure("Handgloves", Body with { Family = TestFace }, TypeScale.None, float.PositiveInfinity, 1);

        shipped.Width.Should().BeApproximately(10 * 17, 0.5f, "every glyph of the shipped face is one em wide");
        FaceResolution.Unresolved.Should().BeEmpty();
    }

    /// <summary>
    /// A face the app ships that names itself after a family the machine has is set in the app's file: the
    /// shell opens the file, where a match by the family's name found the installed Helvetica, measured, and
    /// drew the text in it (#1082).
    /// </summary>
    [MacFact]
    public void AFaceNamedLikeOneTheMachineHas_IsSetInTheFileTheAppShips()
    {
        var clash = new FontFamily("Helvetica", new FontFile(Assembly, "eQuantic.UI.Fonts/clash/Helvetica.ttf", 400, 400));

        var measured = new CoreTextService().Measure("Handgloves", Body with { Family = clash }, TypeScale.None, float.PositiveInfinity, 1);

        measured.Width.Should().BeApproximately(10 * 17, 0.5f, "every glyph of the shipped face is one em wide, and Helvetica's are not");
        FaceResolution.Unresolved.Should().BeEmpty();
    }

    /// <summary>A family is set in its file whatever the theme calls it, the name the file gives itself
    /// included: the shell opens the file. The Windows shell is held to the same (#1099).</summary>
    [MacFact]
    public void AShippedFamily_IsSetInItsFile_WhateverNameTheThemeGivesIt()
    {
        var brand = new FontFamily("Brand Sans", new FontFile(Assembly, "eQuantic.UI.Fonts/TestFace-Regular.ttf", 400, 400));

        var measured = new CoreTextService().Measure("Handgloves", Body with { Family = brand }, TypeScale.None, float.PositiveInfinity, 1);

        measured.Width.Should().BeApproximately(10 * 17, 0.5f, "the file's name table calls the family eQuantic Test Face");
        FaceResolution.Unresolved.Should().BeEmpty();
    }

    /// <summary>Drawn in it too, not only measured: ten boxes, each nine tenths of an em, are ink
    /// no installed face puts on "Handgloves".</summary>
    [MacFact]
    public void AFaceTheAppShips_IsDrawnInThatFace()
    {
        var raster = new CoreTextService().Rasterize("Handgloves", Body with { Family = TestFace }, TypeScale.None,
            float.PositiveInfinity, 1, 1f, TextAlignment.Start)!;

        InkColumns(raster).Should().BeGreaterThan(140);
    }

    [MacFact]
    public void ItsItalicCut_IsTheItalicFile()
    {
        var italic = new CoreTextService().Measure("Handgloves", Body with { Family = TestFace, Italic = true }, TypeScale.None, float.PositiveInfinity, 1);

        italic.Width.Should().BeApproximately(10 * 17, 0.5f, "the italic file is shipped too, and is as wide");
        FaceResolution.Unresolved.Should().BeEmpty();
    }

    [MacFact]
    public void AFileItsAssemblyDoesNotHold_IsReported_AndTheTextFallsBack()
    {
        var missing = new FontFamily("Nowhere Sans", new FontFile(Assembly, "eQuantic.UI.Fonts/Nowhere.ttf", 400, 400));

        var measured = new CoreTextService().Measure("Handgloves", Body with { Family = missing }, TypeScale.None, float.PositiveInfinity, 1);

        FaceResolution.Unresolved.Should().Equal(["Nowhere Sans"]);
        measured.Width.Should().BeLessThan(10 * 17 * 0.8f, "the platform's face is narrower than the shipped one");
    }

    /// <summary>
    /// A family resolves from its files WHOLE or not at all. Its upright file is the shipped face's,
    /// registered in this process by the cases above, and its italic one is not there: it is reported
    /// and set in the platform's face, rather than drawn from the half that registered.
    /// </summary>
    [MacFact]
    public void AFamilyMissingOneOfItsFiles_IsReported_AndTheTextFallsBack()
    {
        var half = new FontFamily("eQuantic Test Face",
            new FontFile(Assembly, "eQuantic.UI.Fonts/TestFace-Regular.ttf", 400, 400),
            new FontFile(Assembly, "eQuantic.UI.Fonts/TestFace-Missing-Italic.ttf", 400, 400, Italic: true));

        var measured = new CoreTextService().Measure("Handgloves", Body with { Family = half }, TypeScale.None, float.PositiveInfinity, 1);

        FaceResolution.Unresolved.Should().Equal(["eQuantic Test Face"]);
        measured.Width.Should().BeLessThan(10 * 17 * 0.8f, "the platform's face, not the half that registered");
    }

    /// <summary>How many columns of the raster carry any ink.</summary>
    internal static int InkColumns(TextRaster raster) =>
        Enumerable.Range(0, raster.Width).Count(x =>
            Enumerable.Range(0, raster.Height).Any(y => raster.Alpha[y * raster.Width + x] > 0));
}
