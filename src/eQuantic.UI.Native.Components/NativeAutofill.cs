using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// What each <see cref="Autofill"/> is to Android, whose names are plain strings, in an assembly every suite reads. UIKit's
/// are constants its library exports, so the iOS shell names those. The switch has no default arm for
/// <see cref="NativeRole"/>'s reason: a member with no name of its own stops the build.
/// </summary>
public static class NativeAutofill
{
    /// <summary>
    /// The hints of a field for Android's autofill service: the platform's own (<c>View.AUTOFILL_HINT_…</c>) and the longer
    /// list the services agreed on later (AndroidX's <c>HintConstants</c>), both where they name one thing differently,
    /// since a service reads whichever it knows. Empty for <see cref="Autofill.None"/>, which is never told of.
    /// </summary>
#pragma warning disable CS8524 // The UNNAMED value, which only a cast makes. CS8509, a named member with no arm, stays an error.
    public static string[] AndroidHints(Autofill autofill) => autofill switch
    {
        Autofill.None => [],
        Autofill.Name => ["personName", "name"],
        Autofill.GivenName => ["personGivenName"],
        Autofill.FamilyName => ["personFamilyName"],
        Autofill.Organization => ["organizationName"],
        Autofill.JobTitle => ["jobTitle"],
        Autofill.Email => ["emailAddress"],
        Autofill.Phone => ["phoneNumber", "phone"],
        Autofill.Url => ["url"],
        Autofill.Username => ["username"],
        Autofill.CurrentPassword => ["password"],
        Autofill.NewPassword => ["newPassword"],
        Autofill.OneTimeCode => ["smsOTPCode"],
        Autofill.StreetAddress => ["streetAddress", "postalAddress"],
        Autofill.StreetAddressLine1 => ["streetAddress"],
        Autofill.StreetAddressLine2 => ["extendedAddress"],
        Autofill.City => ["addressLocality"],
        Autofill.Region => ["addressRegion"],
        Autofill.PostalCode => ["postalCode"],
        Autofill.Country => ["addressCountry"],
        Autofill.CreditCardName => ["creditCardHolderName"],
        Autofill.CreditCardNumber => ["creditCardNumber"],
        Autofill.CreditCardExpiration => ["creditCardExpirationDate"],
        Autofill.CreditCardSecurityCode => ["creditCardSecurityCode"],
        Autofill.Birthday => ["birthDateFull"],
    };
#pragma warning restore CS8524
}
