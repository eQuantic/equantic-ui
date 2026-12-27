namespace eQuantic.UI.Primitives;

/// <summary>
/// What a field asks the browser or the platform to offer from what the person has saved: a name, a postal code, a
/// password, the code a message just brought. A <see cref="TextEntryKind"/> implies its own (an e-mail field is offered
/// the e-mail address), and a field whose kind says too little names it here (#1762). It is what is offered and nothing
/// else: the keyboard and the spelling stay the kind's. Flutter's <c>AutofillHints</c>, typed.
/// </summary>
public enum Autofill : byte
{
    /// <summary>Nothing is offered, whatever the kind implies: the e-mail address of somebody else, an answer that is
    /// new each time.</summary>
    None = 0,

    /// <summary>The person's whole name.</summary>
    Name = 1,

    /// <summary>The name a person is called by, the first in many languages.</summary>
    GivenName = 2,

    /// <summary>The name a person shares with their family, the last in many languages.</summary>
    FamilyName = 3,

    /// <summary>The company or the institution.</summary>
    Organization = 4,

    /// <summary>What the person does there.</summary>
    JobTitle = 5,

    /// <summary>An e-mail address, which <see cref="TextEntryKind.Email"/> implies.</summary>
    Email = 6,

    /// <summary>A telephone number, which <see cref="TextEntryKind.Phone"/> implies.</summary>
    Phone = 7,

    /// <summary>A web address, which <see cref="TextEntryKind.Url"/> implies.</summary>
    Url = 8,

    /// <summary>What the person signs in with, an e-mail address included: beside a <see cref="CurrentPassword"/> the
    /// two are offered together.</summary>
    Username = 9,

    /// <summary>The password saved for this app or site.</summary>
    CurrentPassword = 10,

    /// <summary>A password being chosen: a strong one is offered, and saved.</summary>
    NewPassword = 11,

    /// <summary>The code a message or an authenticator just gave.</summary>
    OneTimeCode = 12,

    /// <summary>The whole street address, in a field of one line or of several.</summary>
    StreetAddress = 13,

    /// <summary>The first line of the street address, in a form that takes each in a field.</summary>
    StreetAddressLine1 = 14,

    /// <summary>The second line of the street address.</summary>
    StreetAddressLine2 = 15,

    /// <summary>The city or the town.</summary>
    City = 16,

    /// <summary>The state, the province or the district.</summary>
    Region = 17,

    /// <summary>The postal code.</summary>
    PostalCode = 18,

    /// <summary>The country, by its name.</summary>
    Country = 19,

    /// <summary>The name on a payment card.</summary>
    CreditCardName = 20,

    /// <summary>A payment card's number.</summary>
    CreditCardNumber = 21,

    /// <summary>The month and the year a payment card expires.</summary>
    CreditCardExpiration = 22,

    /// <summary>A payment card's security code.</summary>
    CreditCardSecurityCode = 23,

    /// <summary>The day the person was born.</summary>
    Birthday = 24,
}
