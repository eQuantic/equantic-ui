using System.Diagnostics.CodeAnalysis;
using System.Reflection;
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

    private readonly string[] _bound;
    private readonly IConfiguration _configuration;

    public RetiredConfigurationRootCheck(IConfiguration configuration)
        : this(configuration, typeof(PhotonOptions))
    {
    }

    /// <param name="configuration">The app's complete configuration.</param>
    /// <param name="options">The options type whose members were bound under the retired root.</param>
    internal RetiredConfigurationRootCheck(
        IConfiguration configuration, [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type options)
    {
        _configuration = configuration;
        _bound = [.. BoundMembers(options)];
    }

    /// <summary>
    /// What the configuration binder reaches in <paramref name="options"/>: a public member with a setter, and a public
    /// member without one whose type holds members of its own (a nested options type, a list, a dictionary), which the
    /// binder walks into. The nested type's members are keys beneath that member, so the member is the one named.
    /// <para>
    /// Native AOT publishes the app that holds this, so the type is told to the trimmer as the members this reads from it
    /// (<see cref="DynamicallyAccessedMembersAttribute"/>): a reflection walk over a type the trimmer cannot see is what
    /// the publish's warning baseline exists to refuse, and the properties of <see cref="PhotonOptions"/> are kept in
    /// the image, as the binder keeps them to bind.
    /// </para>
    /// </summary>
    private static IEnumerable<string> BoundMembers([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type options) =>
        options.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0)
            .Where(property => property.SetMethod is { IsPublic: true } || IsWalkedInto(property.PropertyType))
            .Select(property => property.Name);

    private static bool IsWalkedInto(Type type) =>
        type != typeof(string) && !type.IsPrimitive && !type.IsEnum && type != typeof(decimal) && !type.IsValueType
        && (type.IsClass || type.IsInterface);

    /// <exception cref="InvalidOperationException">The configuration holds a key of <see cref="PhotonOptions"/> under <c>Photon</c>.</exception>
    public void Refuse()
    {
        var left = _configuration.GetSection(Retired).GetChildren().Select(section => section.Key)
            .Where(key => _bound.Contains(key, StringComparer.OrdinalIgnoreCase))
            .ToList();
        if (left.Count == 0) return;

        throw new InvalidOperationException(string.Join(' ', left.Select(key =>
            $"{Retired}:{key} is the old name of a setting: Photon's settings live under {Now}. "
            + $"Write {Now}:{key} (on the command line --{Now}:{key}, in the environment {Now.Replace(":", "__")}__{key}).")));
    }
}
