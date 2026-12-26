using Microsoft.Extensions.Options;

namespace eQuantic.UI.Gtm;

/// <summary>
/// Refuses, when the app starts, settings a container would take without a word and collect nothing by: a data layer with no
/// name, and half of a GTM environment, which loads the live container in the place of the environment's.
/// </summary>
internal sealed class GtmOptionsValidator : IValidateOptions<GtmOptions>
{
    public ValidateOptionsResult Validate(string? name, GtmOptions options)
    {
        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.DataLayerName))
            failures.Add($"{GtmOptions.SectionName}:{nameof(GtmOptions.DataLayerName)} is empty: the container {name} needs the name "
                + "of the data layer it reads.");
        if (string.IsNullOrEmpty(options.EnvironmentAuth) != string.IsNullOrEmpty(options.EnvironmentPreview))
            failures.Add($"{GtmOptions.SectionName} says half of the environment of the container {name}: write both "
                + $"{nameof(GtmOptions.EnvironmentAuth)} and {nameof(GtmOptions.EnvironmentPreview)}, as the environment's own "
                + "snippet has them, or neither for the live container.");
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
