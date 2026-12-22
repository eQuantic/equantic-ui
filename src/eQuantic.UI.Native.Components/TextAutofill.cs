namespace eQuantic.UI.Native.Components;

/// <summary>
/// The autofill a field asks the system for, as a <see cref="TextInputSession"/> reads it from the field's
/// kind: a value of its own for "none", so a shell hands its platform an answer to set and never a missing
/// value (iOS's binding of <c>textContentType</c> refuses a null, and closed the app that handed it one).
/// </summary>
public enum TextAutofill
{
    /// <summary>The field asks for none: a plain, number or decimal field, one that hides what is typed
    /// whatever its kind, and a code surface. The platform's own default stands.</summary>
    None,

    /// <summary>The e-mail address the person has saved.</summary>
    Email,

    /// <summary>The telephone number the person has saved.</summary>
    Phone,

    /// <summary>A web address.</summary>
    Url,
}
