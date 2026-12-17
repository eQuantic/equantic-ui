using Microsoft.Extensions.Configuration;

namespace eQuantic.UI.Native.Hosting;

/// <summary>
/// Refuses an app whose configuration still holds a key Photon's options bound under the root they had before #2375,
/// <c>Photon</c>, naming each key and the one to write instead. Asked in <see cref="PhotonApplicationBuilder.Build"/>,
/// where the configuration is complete and no window is open: a key that is ignored is here not only a lost setting
/// but an instrument that hangs, since <c>--Photon:MaxFrames</c> is how CI asks an app to present its frames and exit.
/// <para>
/// Only the members of <see cref="PhotonOptions"/> are refused, read from the type: <c>Photon</c> is a product name
/// that is not ours (Exit Games' networking SDK is one), and an app's own <c>Photon</c> section, read by its own
/// code, is no key the SDK ever bound and is neither refused nor moved.
/// </para>
/// <para>
/// The root is read here only to fail. It stays through 0.x and 1.x and goes in the first preview of 2.0.
/// </para>
/// </summary>
internal sealed class RetiredConfigurationRootCheck
{
    private const string Retired = "Photon";
    private const string Now = PhotonOptions.SectionName;

    /// <summary>What the binder set from configuration: the options' public members with a setter.</summary>
    private static readonly string[] Bound =
        [.. typeof(PhotonOptions).GetProperties().Where(property => property.SetMethod is { IsPublic: true }).Select(property => property.Name)];

    private readonly IConfiguration _configuration;

    public RetiredConfigurationRootCheck(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    /// <exception cref="InvalidOperationException">The configuration holds a key of <see cref="PhotonOptions"/> under <c>Photon</c>.</exception>
    public void Refuse()
    {
        var left = _configuration.GetSection(Retired).GetChildren().Select(section => section.Key)
            .Where(key => Bound.Contains(key, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (left.Count == 0) return;

        throw new InvalidOperationException(string.Join(' ', left.Select(key =>
            $"{Retired}:{key} is the old name of a setting: Photon's settings live under {Now}. "
            + $"Write {Now}:{key} (on the command line --{Now}:{key}, in the environment {Now.Replace(":", "__")}__{key}).")));
    }
}
