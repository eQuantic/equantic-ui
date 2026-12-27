using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// Fails the start of an app whose configuration still holds a section the SDK bound under the root it had before
/// #2375, <c>EQuantic</c>, naming each one and the key to write instead. The configuration binder ignores a key no
/// property matches and binds an absent section as defaults, so a section renamed without this would be a setting
/// lost in silence: an app that kept <c>EQuantic:ServerActions:AllowedOrigins</c> would refuse its own partner's
/// calls and say nothing about why. Read through the root's children, so the environment form
/// (<c>EQuantic__Uploads__MaxUnfinished</c>) and the command line are refused as a JSON file is.
/// <para>
/// Only the five sections the SDK bound are refused, taken from their <c>SectionName</c> constants: the root was the
/// company's name, and an app may keep sections of its own under it that the SDK never read and that lose nothing.
/// </para>
/// <para>
/// The root is read here only to fail; no value of it reaches an option. It stays through 0.x and 1.x
/// and goes in the first preview of 2.0 (<c>RetiredNamesAreRefusedTests</c> holds the date).
/// </para>
/// </summary>
internal sealed class RetiredConfigurationRootValidator : IValidateOptions<RetiredConfigurationRootOptions>
{
    private const string Retired = "EQuantic";
    private const string Root = "Eq";

    /// <summary>The sections the SDK bound, by the name each one has under <see cref="Root"/>.</summary>
    private static readonly string[] Bound =
    [
        ServerActionsOptions.SectionName, FrameHostOptions.SectionName, ServerEventsOptions.SectionName,
        UploadsOptions.SectionName, ContentSecurityPolicyOptions.SectionName,
    ];

    private readonly IConfiguration _configuration;

    public RetiredConfigurationRootValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public ValidateOptionsResult Validate(string? name, RetiredConfigurationRootOptions options)
    {
        var left = _configuration.GetSection(Retired).GetChildren().Select(section => section.Key)
            .Where(key => Bound.Contains($"{Root}:{key}", StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (left.Count == 0) return ValidateOptionsResult.Success;

        return ValidateOptionsResult.Fail(left.Select(key =>
            $"{Retired}:{key} is the old name of a section: the settings of the SDK live under one root, {Root}. "
            + $"Move it to {Root}:{key} (in the environment {Root}__{key}), and delete {Retired}:{key}."));
    }
}
