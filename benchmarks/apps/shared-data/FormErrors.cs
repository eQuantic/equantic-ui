namespace BenchBoard.Data;

/// <summary>
/// The validation of the form, one rule per field, answered as the message each invalid field shows (an
/// empty string for a valid one). The rules are plain comparisons so every implementation can run them
/// where it runs its components: in the browser for the two that run there, on the server for the third.
/// </summary>
public sealed class FormErrors
{
    public string Name { get; init; } = "";
    public string Email { get; init; } = "";
    public string Age { get; init; } = "";
    public string City { get; init; } = "";
    public string Country { get; init; } = "";
    public string Company { get; init; } = "";
    public string Message { get; init; } = "";
    public string Terms { get; init; } = "";

    /// <summary>How many fields are invalid.</summary>
    public int Count =>
        (Name.Length > 0 ? 1 : 0) + (Email.Length > 0 ? 1 : 0) + (Age.Length > 0 ? 1 : 0) + (City.Length > 0 ? 1 : 0)
        + (Country.Length > 0 ? 1 : 0) + (Company.Length > 0 ? 1 : 0) + (Message.Length > 0 ? 1 : 0) + (Terms.Length > 0 ? 1 : 0);

    /// <summary>Checks an entry against every rule.</summary>
    public static FormErrors Of(FormEntry entry) => new()
    {
        Name = entry.Name.Trim().Length < 2 ? "Name needs at least 2 characters" : "",
        Email = IsEmail(entry.Email) ? "" : "Email is not valid",
        Age = IsAge(entry.Age) ? "" : "Age must be a number from 18 to 120",
        City = entry.City.Trim().Length < 2 ? "City needs at least 2 characters" : "",
        Country = entry.Country.Trim().Length < 2 ? "Country needs at least 2 characters" : "",
        Company = entry.Company.Trim().Length < 2 ? "Company needs at least 2 characters" : "",
        Message = entry.Message.Trim().Length < 10 ? "Message needs at least 10 characters" : "",
        Terms = entry.Terms ? "" : "The terms must be accepted",
    };

    private static bool IsEmail(string value)
    {
        var at = value.IndexOf('@');
        if (at < 1) return false;
        var dot = value.LastIndexOf('.');
        return dot > at + 1 && dot < value.Length - 1 && value.IndexOf(' ') < 0;
    }

    private static bool IsAge(string value)
    {
        if (!int.TryParse(value, out var age)) return false;
        return age >= 18 && age <= 120;
    }
}
