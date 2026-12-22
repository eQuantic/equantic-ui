using eQuantic.UI.Primitives;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The server's half of uploads, configured in <c>AddUI(ui =&gt; ui.UseUploads(uploads =&gt; …))</c>:
/// the policies it accepts files under, and the limits read from <c>EQuantic:Uploads</c>.
/// </summary>
public sealed class UploadsBuilder
{
    private readonly Dictionary<string, UploadPolicy> _policies = new(StringComparer.Ordinal);
    private readonly List<Action<UploadsOptions>> _configurations = [];
    private Type? _storage;

    /// <summary>
    /// The collection <see cref="Register"/> wrote to, once it has: a later <c>AddUI</c> call's lambda is run after the
    /// registration, so the storage it chooses by type is written there when it is chosen, and what the container reads by
    /// value (the settings, the policies) is read from this builder when it is first asked for.
    /// </summary>
    private IServiceCollection? _services;

    internal UploadsBuilder()
    {
    }

    /// <summary>
    /// Accepts files under <paramref name="policy"/>: an upload that names it is refused when its file
    /// is not one of the policy's formats or is larger than its largest size. Several policies may be
    /// accepted, each under its own name; the same policy accepted twice, by a library and by the app,
    /// is accepted once, and so is one declared again with the same name and settings.
    /// </summary>
    /// <exception cref="ArgumentException">Another policy is accepted under the same name.</exception>
    public UploadsBuilder Accept(UploadPolicy policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (_policies.TryGetValue(policy.Name, out var accepted))
        {
            if (ReferenceEquals(accepted, policy) || Declares(accepted, policy)) return this;
            throw new ArgumentException(
                $"Another upload policy is already accepted under the name '{policy.Name}': each policy's name must be unique.",
                nameof(policy));
        }

        _policies.Add(policy.Name, policy);
        return this;
    }

    /// <summary>Whether two policies are one declaration: the same settings, each filter the same label and extensions.</summary>
    private static bool Declares(UploadPolicy accepted, UploadPolicy policy) =>
        accepted.MaxSize == policy.MaxSize && accepted.RequireSignedIn == policy.RequireSignedIn
        && accepted.Filters.Count == policy.Filters.Count
        && accepted.Filters.Zip(policy.Filters).All(pair =>
            pair.First.Label == pair.Second.Label && pair.First.Extensions.SequenceEqual(pair.Second.Extensions));

    /// <summary>
    /// Keeps the uploads in <typeparamref name="TStorage"/>, registered as a singleton, instead of the
    /// folder of this instance's disk: an app that runs several instances gives them a storage they all
    /// reach, so every part of an upload, and the Server Action that receives it, may reach any of them.
    /// </summary>
    public UploadsBuilder UseStorage<TStorage>() where TStorage : class, IUploadStorage
    {
        _storage = typeof(TStorage);
        if (_services is not null) RegisterStorage(_services);
        return this;
    }

    /// <summary>Overrides the settings read from <c>EQuantic:Uploads</c>.</summary>
    public UploadsBuilder Configure(Action<UploadsOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        _configurations.Add(configure);
        return this;
    }

    internal void Register(IServiceCollection services)
    {
        _services = services;
        // One Configure that reads the list when the options are first asked for, so a setting a later AddUI call makes
        // is honoured.
        var options = services.AddOptions<UploadsOptions>().BindConfiguration(UploadsOptions.SectionName)
            .Configure(uploads =>
            {
                foreach (var configure in _configurations) configure(uploads);
            });
        // A limit the uploads cannot run with stops the app from starting, instead of refusing each
        // person who uploads.
        options.ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<UploadsOptions>, UploadsOptionsValidator>());

        services.TryAddSingleton(TimeProvider.System);
        // Read when the first upload arrives, after every Accept the app's AddUI made.
        services.TryAddSingleton(_ => new UploadPolicies(_policies.Values));
        RegisterStorage(services);
        services.TryAddSingleton<UploadStore>();
        services.TryAddSingleton<TusStorageAdapter>();
        services.TryAddSingleton<UploadProtocol>();
        services.AddHostedService<ExpiredUploadsCleaner>();
    }

    /// <summary>The folder of this instance's disk unless the app chose a storage, which takes the place of whatever was registered.</summary>
    private void RegisterStorage(IServiceCollection services)
    {
        if (_storage is null) services.TryAddSingleton<IUploadStorage, FolderUploadStorage>();
        else services.Replace(ServiceDescriptor.Singleton(typeof(IUploadStorage), _storage));
        services.Replace(ServiceDescriptor.Singleton(new UploadsStorageChoice(_storage is not null)));
    }
}
