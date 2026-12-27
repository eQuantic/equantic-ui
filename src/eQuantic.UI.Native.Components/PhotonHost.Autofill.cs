using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>The fields of the frame a platform's autofill may fill, and the filling (<see cref="AutofillSession"/>, #1762).</summary>
public sealed partial class PhotonHost
{
    /// <summary>The fields of the last frame that ask to be filled, in the order Tab walks them, and after them those a
    /// composite keeps out of it. A field scrolled out of view is among them: it is still in the form.</summary>
    internal List<AutofillField> FieldsToFill()
    {
        var fields = new List<AutofillField>();
        if (_lastFrame is not { } frame) return fields;
        for (var i = 0; i < frame.FocusStops.Count; i++) Add(frame.FocusStops[i]);
        for (var i = 0; i < frame.ApartStops.Count; i++) Add(frame.ApartStops[i].Stop);
        return fields;

        void Add(FocusStop stop)
        {
            if (Asks(stop) is { } field) fields.Add(field);
        }
    }

    /// <summary>The field being edited, when it asks to be filled.</summary>
    internal AutofillField? FieldToFill() =>
        _textAt is { } at && _lastFrame?.HolderOf(at.Id) is { } stop ? Asks(stop) : null;

    /// <summary>
    /// Puts what the platform offered into a field of the frame: the one being edited, as an edit the keyboard makes, or
    /// another of the same form, whose caret is nobody's. Answers false, and changes nothing, for a field that is gone,
    /// that takes no text, or that asked for nothing.
    /// </summary>
    internal bool Fill(int id, string text)
    {
        if (_lastFrame?.HolderOf(id) is not { Entry: { OnChanged: not null } entry } stop || Asks(stop) is null) return false;
        if (_textAt?.Id == id) return UpdateEditingValue(TextEditingValue.Collapsed(text, text.Length));
        if (entry.Lines <= 1) text = Flattened(TextEditingValue.Collapsed(text, text.Length)).Text;
        FieldText.Typed(stop.Element, entry, text);
        NeedsRender = true;
        entry.OnChanged(text);
        return true;
    }

    private AutofillField? Asks(FocusStop stop) =>
        stop.Entry is { Disabled: false, Autofill: { } autofill and not Autofill.None } entry
            ? new AutofillField(stop.Id, autofill, FieldText.Of(stop.Element, entry),
                entry.Label is { Length: > 0 } name ? name : entry.Placeholder,
                stop.Bounds with { Y = stop.Bounds.Y - _lift }, entry.Obscure, _textAt?.Id == stop.Id)
            : null;
}
