using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// Refuses, when the app starts, a theme cookie no browser would keep: a name that is no cookie's, which the browser drops
/// without a word, and a lifetime of no day, which removes the cookie as it is written. Either would leave the visitor's
/// choice forgotten on every page with nothing saying why.
/// </summary>
internal sealed class ThemeCookieOptionsValidator : IValidateOptions<ThemeCookieOptions>
{
    /// <summary>What a cookie's name may hold beside letters and digits: a token of RFC 9110, which RFC 6265 names it by.</summary>
    private const string TokenMarks = "!#$%&'*+-.^_`|~";

    public ValidateOptionsResult Validate(string? name, ThemeCookieOptions options)
    {
        if (!options.Enabled) return ValidateOptionsResult.Success;

        var failures = new List<string>();
        if (string.IsNullOrEmpty(options.Name) || !options.Name.All(c => char.IsAsciiLetterOrDigit(c) || TokenMarks.Contains(c)))
            failures.Add($"{ThemeCookieOptions.SectionName}:{nameof(ThemeCookieOptions.Name)} is '{options.Name}', which no cookie "
                + "can be named: write letters, digits, '-', '_' and '.', with no space.");
        if (options.Days < 1)
            failures.Add($"{ThemeCookieOptions.SectionName}:{nameof(ThemeCookieOptions.Days)} is {options.Days}, and it must be at "
                + $"least 1: to remember nothing, set {nameof(ThemeCookieOptions.Enabled)} to false.");
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
