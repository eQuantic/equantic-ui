using eQuantic.UI.Primitives;

namespace eQuantic.UI.Masking;

/// <summary>
/// What a masked field showed, so undo takes back the last thing and redo makes it again (#1972). <c>MaskedTextBox</c>
/// has none (<c>CanUndo</c> is false), so the rules are the code editor's (<c>CodeHistory</c>), made smaller by what a
/// mask is:
/// <list type="bullet">
/// <item>a run of typed characters is one step, until a deletion, a paste or a caret moved elsewhere breaks it;</item>
/// <item>a new step drops what could be redone;</item>
/// <item>at most <see cref="Limit"/> steps are kept, the oldest dropped first;</item>
/// <item>a field whose text the formatter did not write (a form reset, a page that rewrote it) clears it, so undo never
/// brings back what the page took away.</item>
/// </list>
/// </summary>
internal sealed class MaskHistory
{
    public const int Limit = 100;

    private readonly List<TextEditingValue> _undo = [];
    private readonly List<TextEditingValue> _redo = [];

    /// <summary>The last value the formatter answered, or null before the first.</summary>
    private TextEditingValue? _shown;

    /// <summary>Whether the last step was typing that the next typed character goes on with.</summary>
    private bool _typing;

    /// <summary>Takes the field's state as a host hands it: a text the formatter did not write clears the history, and
    /// a caret moved elsewhere ends the run of typing.</summary>
    public void Meet(TextEditingValue current)
    {
        if (_shown is not { } shown) return;
        if (shown.Text != current.Text)
        {
            _undo.Clear();
            _redo.Clear();
            _typing = false;
        }
        else if (shown.SelectionBase != current.SelectionBase || shown.SelectionExtent != current.SelectionExtent)
        {
            _typing = false;
        }
    }

    /// <summary>Records that <paramref name="edit"/> made <paramref name="answer"/> of <paramref name="current"/>. An edit
    /// that changed no text is no step.</summary>
    public void Record(TextEditingValue current, TextEditingValue answer, TextEditKind edit)
    {
        if (answer.Text != current.Text)
        {
            var typed = edit == TextEditKind.Typed;
            if (!(typed && _typing))
            {
                _undo.Add(current);
                if (_undo.Count > Limit) _undo.RemoveAt(0);
            }
            _redo.Clear();
            _typing = typed;
        }
        _shown = answer;
    }

    /// <summary>The value before the last step, or null when there is none.</summary>
    public TextEditingValue? Undo(TextEditingValue current) => Move(_undo, _redo, current);

    /// <summary>The value the last undo took back, or null when there is none.</summary>
    public TextEditingValue? Redo(TextEditingValue current) => Move(_redo, _undo, current);

    /// <summary>Ends the run of typing: the next typed character starts a step of its own.</summary>
    public void Break() => _typing = false;

    private TextEditingValue? Move(List<TextEditingValue> from, List<TextEditingValue> to, TextEditingValue current)
    {
        Meet(current);
        if (from.Count == 0) return null;
        var value = from[^1];
        from.RemoveAt(from.Count - 1);
        to.Add(current);
        _typing = false;
        _shown = value;
        return value;
    }
}
