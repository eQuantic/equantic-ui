namespace eQuantic.UI.Code;

/// <summary>HTML, with the CSS of a <c>&lt;style&gt;</c> and the JavaScript of a <c>&lt;script&gt;</c> read as what they are.</summary>
public sealed class HtmlLanguage : MarkupLanguage
{
    private const int Script = 1;
    private const int Style = 2;
    private const int Data = 3;
    private const int Text = 4;

    public override string Name => "HTML";

    protected override bool HasBareAttributes => true;

    protected override bool IsVoid(string name) => Void.Contains(name.ToLowerInvariant());

    protected override int ElementOf(string name) => name.ToLowerInvariant() switch
    {
        "script" => Script,
        "style" => Style,
        _ => 0,
    };

    /// <summary>A script's <c>type</c> says what it holds: JavaScript when it names it, a module or nothing, data when it is JSON, and
    /// text to the page when it is anything else, a template's.</summary>
    protected override int ElementAfter(int element, string attribute, string value)
    {
        if (element is not (Script or Data or Text) || !attribute.Equals("type", StringComparison.OrdinalIgnoreCase)) return element;
        var type = value.Trim().ToLowerInvariant();
        if (type is "" or "module" || type.EndsWith("javascript", StringComparison.Ordinal)) return Script;
        return type is "importmap" or "speculationrules" || type.EndsWith("json", StringComparison.Ordinal) ? Data : Text;
    }

    protected override ICodeLanguage? LanguageOf(int element) => element switch
    {
        Script => CodeLanguages.TypeScript,
        Style => CodeLanguages.Css,
        Data => CodeLanguages.Json,
        Text => CodeLanguages.PlainText,
        _ => null,
    };

    protected override string NameOf(int element) => element == Style ? "style" : "script";

    private static readonly HashSet<string> Void =
        ["area", "base", "br", "col", "embed", "hr", "img", "input", "link", "meta", "source", "track", "wbr"];
}
