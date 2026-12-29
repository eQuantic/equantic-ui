using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>The fields of the frame a platform's autofill may fill, and the filling (<see cref="AutofillSession"/>, #1762).</summary>
public sealed partial class PhotonHost
{
    /// <summary>The fields of the last frame that ask to be filled, in the order Tab walks them, and after them those a
    /// composite keeps out of it. A field scrolled out of view is among them: it is still in the form. One that an open
    /// modal layer covers is not: nobody can reach it, and filling it would change what nobody sees.</summary>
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

    /// <summary>The same fields, each with the name a screen reader says: the title over a described field names it, and the
    /// entry it is over does not know. For the platform that asks for the whole form, and not for every frame.</summary>
    internal List<AutofillField> NamedFieldsToFill()
    {
        var fields = FieldsToFill();
        if (fields.Count == 0) return fields;
        var names = new Dictionary<int, string>();
        foreach (var node in Semantics())
            if (node.Label is { Length: > 0 }) names[node.Id] = node.Label;
        for (var i = 0; i < fields.Count; i++)
            fields[i] = fields[i] with { Name = names.GetValueOrDefault(fields[i].Id) };
        return fields;
    }

    /// <summary>Whether the last frame draws the field at <paramref name="id"/>, whatever covers it and whether or not it
    /// takes input now.</summary>
    internal bool Draws(int id)
    {
        if (_lastFrame is not { } frame) return false;
        if (frame.HolderOf(id) is not null) return true;
        for (var i = 0; i < frame.DisabledFields.Count; i++)
            if (frame.DisabledFields[i] == id) return true;
        return false;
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

    // A disabled field is no stop of the frame, so none reaches here.
    private AutofillField? Asks(FocusStop stop) =>
        stop.Entry is { Autofill: { } autofill and not Autofill.None } entry && Reachable(stop)
            ? new AutofillField(stop.Id, autofill, FieldText.Of(stop.Element, entry), null,
                stop.Bounds with { Y = stop.Bounds.Y - _lift }, entry.Obscure, _textAt?.Id == stop.Id)
            : null;

    /// <summary>Whether <paramref name="stop"/> stands in the topmost modal layer that is open, or none is.</summary>
    private bool Reachable(FocusStop stop)
    {
        if (_modalLayers.Count == 0) return true;
        if (_lastFrame!.ChainOf(stop) is not { } chain) return false;
        for (var i = 0; i < chain.Count; i++)
            if (ReferenceEquals(chain[i].Node, _modalLayers[^1].Scope)) return true;
        return false;
    }
}
