using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// A page's own code reaches the mask engine as an app's does (#1970): the statements go through eqc, which routes
/// <c>eQuantic.UI.Masking</c> to the runtime the page imports (<c>RuntimeProvidedTypeScanner</c>), in the scope the
/// SDK's <c>&lt;Using Include="eQuantic.UI.Masking" /&gt;</c> gives every file, and answer under pt-BR what .NET
/// answers: a raw CPF fitted, and the values a text holds.
/// </summary>
public class MaskAppConformanceTests
{
    private const string InScope = ConformanceRunner.VocabularyPrelude + " using eQuantic.UI.Masking;";

    [SkippableTheory]
    [InlineData("return new MaskFormatter(@\"000\\.000\\.000-00\").Fit(\"12345678901\");")]
    [InlineData("return new MaskFormatter(\"000.000.000-00\").Fit(\"12345678901\");")]
    [InlineData("""
        MaskedText read = new MaskFormatter("(99) 9999-9999").Read("(1 ) 2345-678");
        return read.Value + "|" + read.Text + "|" + read.MaskCompleted + "|" + read.MaskFull;
        """)]
    [InlineData("""
        var cpf = new MaskFormatter("000.000.000-00");
        var value = cpf.Format(TextEditingValue.Collapsed("123", 3), new TextEdit(3, 3, "4", TextEditKind.Typed));
        return value.Text + "|" + value.SelectionBase + "|" + cpf.IsLiteral(value.Text, 3);
        """)]
    public void APagesCode_ReachesTheMaskEngineAsAnAppDoes(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNet(statements, "pt-BR", InScope);
    }
}
