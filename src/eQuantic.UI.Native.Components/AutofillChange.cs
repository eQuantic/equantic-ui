namespace eQuantic.UI.Native.Components;

/// <summary>What a shell owes its platform's autofill after a frame (<see cref="AutofillSession.Poll"/>).</summary>
/// <param name="Left">The field the caret left, which nothing is offered for any more, or null. It is <paramref name="Entered"/>
/// too when the field moved, or asks for something else: what was offered goes, and comes back as it is now.</param>
/// <param name="Entered">The field the caret entered, which the platform may offer something for now, or null.</param>
/// <param name="Changed">The fields the platform was told of that hold something else now, typed or filled. It keeps a
/// copy of each to know what to save, so it is told.</param>
/// <param name="Finished">Every field the platform was told of left the screen: the form was sent, or left. It may offer to
/// save what was typed. One that is disabled, or that a dialog covers, is still on it.</param>
public readonly record struct AutofillChange(
    int? Left, AutofillField? Entered, IReadOnlyList<AutofillField> Changed, bool Finished)
{
    /// <summary>Whether there is nothing to tell, as in a change nobody wrote.</summary>
    public bool IsNone => Left is null && Entered is null && Changed is not { Count: > 0 } && !Finished;
}
