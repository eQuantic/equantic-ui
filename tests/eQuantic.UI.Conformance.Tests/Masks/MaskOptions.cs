using System.Text.Json.Nodes;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The options of a <see cref="System.ComponentModel.MaskedTextProvider"/> a corpus case sets, each by .NET's own name,
/// and null where the case leaves .NET's default. The constructor takes the first four; the rest are properties set
/// after it.
/// </summary>
public sealed record MaskOptions(
    bool? AllowPromptAsInput = null,
    bool? AsciiOnly = null,
    char? PromptChar = null,
    char? PasswordChar = null,
    bool? ResetOnPrompt = null,
    bool? ResetOnSpace = null,
    bool? SkipLiterals = null,
    bool? IncludeLiterals = null,
    bool? IncludePrompt = null)
{
    public static readonly MaskOptions None = new();

    /// <summary>The options the case set, in declaration order, as the corpus writes them.</summary>
    public JsonObject ToJson()
    {
        var json = new JsonObject();
        if (AllowPromptAsInput is { } allowPrompt) json["AllowPromptAsInput"] = allowPrompt;
        if (AsciiOnly is { } asciiOnly) json["AsciiOnly"] = asciiOnly;
        if (PromptChar is { } promptChar) json["PromptChar"] = promptChar.ToString();
        if (PasswordChar is { } passwordChar) json["PasswordChar"] = passwordChar.ToString();
        if (ResetOnPrompt is { } resetOnPrompt) json["ResetOnPrompt"] = resetOnPrompt;
        if (ResetOnSpace is { } resetOnSpace) json["ResetOnSpace"] = resetOnSpace;
        if (SkipLiterals is { } skipLiterals) json["SkipLiterals"] = skipLiterals;
        if (IncludeLiterals is { } includeLiterals) json["IncludeLiterals"] = includeLiterals;
        if (IncludePrompt is { } includePrompt) json["IncludePrompt"] = includePrompt;
        return json;
    }
}
