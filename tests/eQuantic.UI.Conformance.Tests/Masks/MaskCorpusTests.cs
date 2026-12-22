using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The corpus the mask engine is held to (#1968) is what .NET answers: the real
/// <see cref="System.ComponentModel.MaskedTextProvider"/> of the runtime the tests run on, and winforms'
/// <c>MaskedTextBox</c> composites transcribed over it (<see cref="MaskedTextBoxComposites"/>). Regenerated in memory
/// on every run and compared case by case, so a .NET servicing change or a case edited by hand fails here, naming the
/// case. Rewritten only under <c>EQ_UPDATE_MASK_CORPUS=1</c>.
/// </summary>
public class MaskCorpusTests
{
    [Fact]
    public void TheCorpus_IsWhatDotNetAnswers()
    {
        var update = Environment.GetEnvironmentVariable(MaskCorpusFile.UpdateVariable) == "1";
        var difference = MaskCorpusFile.Pinned().Difference(MaskCorpusMeasurement.OfDotNet().Measure(), update);

        difference.Should().BeNull(
            $"the pinned corpus is what .NET answers; when .NET moved on purpose, regenerate it with {MaskCorpusFile.UpdateVariable}=1 and read the diff");
    }

    /// <summary>
    /// Both ways, on a copy: a case edited by hand fails without the variable and leaves the file as it was, and the
    /// variable writes what .NET answers over it.
    /// </summary>
    [Fact]
    public void TheCorpus_IsNotRewrittenWithoutTheVariable()
    {
        var pinned = MaskCorpusFile.Pinned();
        var copy = new MaskCorpusFile(Path.Combine(Path.GetTempPath(), $"mask-corpus-{Guid.NewGuid():N}.json"));
        try
        {
            var edited = pinned.Read();
            var step = edited["cases"]![0]!["steps"]![3]!["state"]!.AsObject();
            step["literalsOnly"] = "999,9";
            File.WriteAllText(copy.Path, MaskCorpusFile.Write(edited));
            var handEdited = File.ReadAllBytes(copy.Path);
            var measured = MaskCorpusMeasurement.OfDotNet().Measure();

            copy.Difference(measured, update: false).Should().Contain("'cpf typed digit by digit'",
                "a case edited by hand is not what .NET answers, and the failure names it");
            File.ReadAllBytes(copy.Path).Should().Equal(handEdited, "a failing run never rewrites the corpus");

            copy.Difference(measured, update: true).Should().BeNull();
            copy.Difference(measured, update: false).Should().BeNull("the variable wrote what .NET answers");
            File.ReadAllText(copy.Path).Should().Be(File.ReadAllText(pinned.Path), "what it wrote is the pinned corpus");
        }
        finally
        {
            File.Delete(copy.Path);
        }
    }
}
