namespace eQuantic.UI.Server;

/// <summary>
/// What <c>AddUI</c> leaves in the collection to say it has run, and the <see cref="UIOptions"/> it made: the next call
/// finds it and adds to that object (#2366). A marker of its own and not the options, since an app may register a
/// <see cref="UIOptions"/> itself, and that is no earlier call of <c>AddUI</c>.
/// </summary>
internal sealed record AddUIRegistration(UIOptions Options);
