using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The conversation between a platform's autofill and a host, kept in one place so a shell only translates it, as
/// <see cref="TextInputSession"/> keeps the keyboard's: which fields of the screen ask to be filled and with what, which
/// one the caret is in, and what each holds as the platform last heard (#1762).
/// <para>
/// Every field of the frame that asks is told of, not only the one being edited: a person signs in with a name AND a
/// password, and a service that sees both fills both at one touch. Flutter needs an <c>AutofillGroup</c> around the two
/// for that. The frame already knows its fields.
/// </para>
/// </summary>
public sealed class AutofillSession
{
    private readonly PhotonHost _host;

    /// <summary>What each field the platform was told of held when it last heard.</summary>
    private readonly Dictionary<int, string> _told = [];

    /// <summary>The field the platform believes the caret is in, and what it asked for then.</summary>
    private (int Id, Autofill Autofill)? _entered;

    public AutofillSession(PhotonHost host) => _host = host;

    /// <summary>The fields of the frame that ask to be filled, in the order Tab walks them. The platform is told of them,
    /// so from here <see cref="Poll"/> says when one of them changes and when they are gone.</summary>
    public IReadOnlyList<AutofillField> Fields()
    {
        var fields = _host.FieldsToFill();
        _told.Clear();
        foreach (var field in fields) _told[field.Id] = field.Text;
        return fields;
    }

    /// <summary>What the platform is owed after a frame. Each answer is given once, and the shell is assumed to have passed
    /// it on.</summary>
    public AutofillChange Poll()
    {
        var editing = _host.FieldToFill();
        int? left = null;
        AutofillField? entered = null;
        (int, Autofill)? now = editing is { } field ? (field.Id, field.Autofill) : null;
        if (now != _entered)
        {
            left = _entered?.Id;
            entered = editing;
            _entered = now;
        }

        if (_told.Count == 0) return new AutofillChange(left, entered, [], false);

        var fields = _host.FieldsToFill();
        var stands = false;
        List<AutofillField>? changed = null;
        foreach (var known in fields)
        {
            if (!_told.TryGetValue(known.Id, out var text)) continue;
            stands = true;
            if (text == known.Text) continue;
            _told[known.Id] = known.Text;
            (changed ??= []).Add(known);
        }

        if (!stands) _told.Clear();
        return new AutofillChange(left, entered, changed is null ? [] : changed, !stands);
    }

    /// <summary>The platform fills a field with what the person chose. Answers false, and changes nothing, for one that is
    /// gone, disabled, or never asked.</summary>
    public bool Fill(int id, string text) => _host.Fill(id, text);
}
