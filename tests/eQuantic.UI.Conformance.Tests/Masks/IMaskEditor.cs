namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// <c>MaskedTextBox</c>'s editing of a mask, over whatever answers it: winforms' composites transcribed over the real
/// provider (<see cref="MaskedTextBoxComposites"/>) or the SDK's engine. A rejected character is told to
/// <c>rejected</c> by its hint's .NET name, as <c>MaskInputRejected</c> tells it.
/// </summary>
public interface IMaskEditor
{
    int SelectionStart { get; set; }
    int SelectionLength { get; set; }
    bool MaskCompleted { get; }
    bool MaskFull { get; }
    string ToString(bool includePrompt, bool includeLiterals);

    void Type(char input, bool overwrite, Action<string> rejected);
    void Delete(bool forward, Action<string> rejected);
    void Paste(string text, Action<string> rejected);
    void SetText(string text, Action<string> rejected);
}
