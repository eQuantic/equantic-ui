using eQuantic.UI.Masking;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>The SDK's <see cref="MaskEditor"/>, asked through <see cref="IMaskEditor"/> what the corpus asked winforms'
/// composites over .NET's provider.</summary>
public sealed class EngineEditor : IMaskEditor
{
    internal MaskEditor Editor { get; }

    internal EngineEditor(MaskEditor editor) => Editor = editor;

    /// <summary>A field of the case's mask, in the culture the thread is in.</summary>
    public static EngineEditor Of(MaskEditingCase c) => new(new MaskEditor(new MaskEngine(c.Mask)));

    public int SelectionStart { get => Editor.SelectionStart; set => Editor.SelectionStart = value; }
    public int SelectionLength { get => Editor.SelectionLength; set => Editor.SelectionLength = value; }
    public bool MaskCompleted => Editor.Engine.MaskCompleted;
    public bool MaskFull => Editor.Engine.MaskFull;
    public string ToString(bool includePrompt, bool includeLiterals) => Editor.Engine.ToStringWith(includePrompt, includeLiterals);

    public void Type(char input, bool overwrite, Action<string> rejected) => Editor.Type(input, overwrite, hint => rejected(hint.ToString()));
    public void Delete(bool forward, Action<string> rejected) => Editor.Delete(forward, hint => rejected(hint.ToString()));
    public void Paste(string text, Action<string> rejected) => Editor.Paste(text, hint => rejected(hint.ToString()));
    public void SetText(string text, Action<string> rejected) => Editor.SetText(text, hint => rejected(hint.ToString()));
}
