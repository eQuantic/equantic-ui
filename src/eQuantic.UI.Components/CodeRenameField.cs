using System;
using eQuantic.UI.Code;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Components;

/// <summary>
/// The field an editor draws at the name being renamed (#1121): under the name, so the person still reads it where it
/// stands, and over it where the view has no room below. Enter renames and Escape leaves, as in VS Code. It draws
/// <see cref="CodeRename"/> and keeps nothing.
/// </summary>
internal static class CodeRenameField
{
    /// <summary>How wide the field is, in a view that has the room.</summary>
    private const float Width = 220;

    /// <summary>The room it needs under the name before it stands over it: its own height, coat included.</summary>
    private const float Height = 48;

    /// <summary>
    /// The field for <paramref name="rename"/>, whose name starts at <paramref name="at"/> on a line
    /// <paramref name="lineHeight"/> tall, both in the coordinates of the editor's frame, kept inside its
    /// <paramref name="view"/> (a width of zero while nothing has measured it), and the stop of <paramref name="stop"/>.
    /// Whatever a key does goes through <paramref name="act"/>.
    /// </summary>
    internal static Positioned Build(ComponentContext context, CodeRename rename, FocusNode stop, Point at,
        float lineHeight, Size view, Action<Action> act)
    {
        var width = view.Width > 0 ? MathF.Min(Width, MathF.Max(Space.S4 * 6, view.Width - 2 * Space.S2)) : Width;
        var x = view.Width > 0 ? MathF.Max(Space.S2, MathF.Min(at.X, view.Width - width - Space.S2)) : at.X;
        var below = at.Y + lineHeight;
        var above = below + Height > view.Height && at.Y >= Height;
        // A name scrolled out of the view leaves its field at the edge it left by, where the person still types. An
        // editor of a line or two has no room for it on either side, and it hangs under the frame.
        var lowest = view.Height >= 2 * Height ? view.Height - Height : view.Height;
        var top = MathF.Max(0, MathF.Min(above ? at.Y - Height : below, lowest));

        var entry = new TextEntry(rename.Text,
            typed => act(() => rename.Text = typed),
            label: SdkStrings.NewName,
            onSubmit: () => act(() => rename.Accept()),
            role: TypeRole.BodyL,
            autofocus: true,
            selectOnFocus: true);
        var field = new Shortcut(new Focus(entry, stop, false, focused => rename.FieldFocusChanged(focused)),
            KeyChord.Escape, () => act(() => rename.Close()), focusScoped: true);
        return new Positioned(CodeFindBar.Coat(context.Theme, field, width), top: top, start: x);
    }
}
