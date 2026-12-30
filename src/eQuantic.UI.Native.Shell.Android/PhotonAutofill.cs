using Android.Util;
using Android.Views;
using Android.Views.Autofill;
using eQuantic.UI.Native.Components;
using AndroidRect = Android.Graphics.Rect;

namespace eQuantic.UI.Native.Shell.Android;

/// <summary>
/// The screen's fields as Android's autofill sees them. The window holds one view, so each field is a VIRTUAL child of it,
/// as its semantics are (<see cref="PhotonAccessibility"/>): the service asks for the structure when the caret enters a
/// field that asks to be filled, offers what the person saved, and hands back what they chose
/// (<see cref="AutofillSession"/> says which fields, and when one changes).
/// </summary>
internal sealed class PhotonAutofill
{
    private readonly View _view;
    private readonly AutofillSession _session;
    private readonly AutofillManager _manager;

    internal PhotonAutofill(View view, AutofillSession session, AutofillManager manager)
    {
        _view = view;
        _session = session;
        _manager = manager;
    }

    /// <summary>After a frame, and before the key that submits a form, whose last edit no frame would tell: the caret entered
    /// or left a field, a field changed, or the form is gone. Leaving is told before entering, so the service moves from one
    /// to the other, and a form that is gone is committed, which is when the service offers to save what was typed.</summary>
    internal void Sync()
    {
        var change = _session.Poll();
        if (change.IsNone) return;
        if (change.Left is { } left) _manager.NotifyViewExited(_view, left);
        foreach (var field in change.Changed)
            _manager.NotifyValueChanged(_view, field.Id, AutofillValue.ForText(field.Text));
        if (change.Finished) _manager.Commit();
        if (change.Entered is { } entered) _manager.NotifyViewEntered(_view, entered.Id, OnScreen(entered));
    }

    /// <summary>On a tick that draws nothing: the field that moved until the last frame has come to rest.</summary>
    internal void Rest()
    {
        if (_session.Moving) Sync();
    }

    /// <summary>Describes every field that asks. A hidden field's value is a secret, which the service must neither show
    /// nor log, and <c>DataIsSensitive</c> says so. It is told what the field holds all the same, as a native password
    /// field tells it, since that is what it saves.</summary>
    internal void Describe(ViewStructure structure)
    {
        var fields = _session.Fields();
        if (fields.Count == 0 || structure.AutofillId is not { } parent) return;
        var first = structure.AddChildCount(fields.Count);
        for (var i = 0; i < fields.Count; i++)
        {
            var field = fields[i];
            if (structure.NewChild(first + i) is not { } child) continue;
            var box = InView(field);
            child.SetAutofillId(parent, field.Id);
            child.SetAutofillHints(NativeAutofill.AndroidHints(field.Autofill));
            child.SetAutofillType(AutofillType.Text);
            child.SetAutofillValue(AutofillValue.ForText(field.Text));
            child.SetClassName("android.widget.EditText");
            child.SetVisibility(ViewStates.Visible);
            child.SetEnabled(true);
            child.SetFocusable(true);
            child.SetFocused(field.Editing);
            child.SetDataIsSensitive(field.Obscure);
            child.SetDimens(box.Left, box.Top, 0, 0, box.Width(), box.Height());
            if (field.Name is { Length: > 0 } name) child.Hint = name;
        }
    }

    /// <summary>Puts what the person chose into each field the service filled.</summary>
    internal void Fill(SparseArray values)
    {
        for (var i = 0; i < values.Size(); i++)
            if (values.ValueAt(i) is AutofillValue { IsText: true, TextValue: { } text })
                _session.Fill(values.KeyAt(i), text);
    }

    private AndroidRect InView(AutofillField field)
    {
        var density = _view.Resources?.DisplayMetrics?.Density ?? 1f;
        return new AndroidRect(
            (int)(field.Bounds.Left * density), (int)(field.Bounds.Top * density),
            (int)(field.Bounds.Right * density), (int)(field.Bounds.Bottom * density));
    }

    private AndroidRect OnScreen(AutofillField field)
    {
        var box = InView(field);
        var origin = new int[2];
        _view.GetLocationOnScreen(origin);
        box.Offset(origin[0], origin[1]);
        return box;
    }
}
