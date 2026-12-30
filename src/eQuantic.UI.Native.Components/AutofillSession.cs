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

    /// <summary>The field the platform believes the caret is in: what it asked for then, and where it was.</summary>
    private AutofillField? _entered;

    /// <summary>Where the field being edited was at the last <see cref="Poll"/>.</summary>
    private Rect? _seenAt;

    public AutofillSession(PhotonHost host) => _host = host;

    /// <summary>The field the platform believes the caret is in was drawn somewhere else than it was told, and has not been
    /// seen at rest: a shell asks <see cref="Poll"/> once more when it has no frame to draw.</summary>
    public bool Moving => _entered is { } known && _seenAt is { } at && at != known.Bounds;

    /// <summary>The fields of the frame that ask to be filled, in the order Tab walks them. The platform is told of them,
    /// so from here <see cref="Poll"/> says when one of them changes and when they are gone.</summary>
    public IReadOnlyList<AutofillField> Fields()
    {
        var fields = _host.NamedFieldsToFill();
        _told.Clear();
        foreach (var field in fields) _told[field.Id] = field.Text;
        return fields;
    }

    /// <summary>What the platform is owed after a frame. Each answer is given once, and the shell is assumed to have passed
    /// it on. It may be asked between two frames as well: an edit is owed as soon as it is made.</summary>
    public AutofillChange Poll()
    {
        var editing = _host.FieldToFill();
        int? left = null;
        AutofillField? entered = null;
        // A field that moved, as the keyboard rose over it or the page scrolled, is entered again where it came to rest: the
        // platform draws what it offers beside the bounds it was told. Not at each step, which would close the offer and
        // open it again all the way.
        var moved = _entered is { } known && editing is { } field && field.Bounds != known.Bounds && field.Bounds == _seenAt;
        if (moved || editing?.Id != _entered?.Id || editing?.Autofill != _entered?.Autofill)
        {
            left = _entered?.Id;
            entered = editing;
            _entered = editing;
        }
        _seenAt = editing?.Bounds;

        if (_told.Count == 0) return new AutofillChange(left, entered, [], false);

        var fields = _host.FieldsToFill();
        List<AutofillField>? changed = null;
        foreach (var asking in fields)
        {
            if (!_told.TryGetValue(asking.Id, out var text) || text == asking.Text) continue;
            _told[asking.Id] = asking.Text;
            (changed ??= []).Add(asking);
        }

        // What is on the screen, not what may be filled: a form disabled while it is being sent, and one a dialog covers,
        // are not over, and a platform told so would offer to save a password nobody has accepted yet.
        var stands = _told.Keys.Any(_host.Draws);
        if (!stands) _told.Clear();
        return new AutofillChange(left, entered, changed is null ? [] : changed, !stands);
    }

    /// <summary>The platform fills a field with what the person chose. Answers false, and changes nothing, for one that is
    /// gone, disabled, or never asked.</summary>
    public bool Fill(int id, string text) => _host.Fill(id, text);
}
