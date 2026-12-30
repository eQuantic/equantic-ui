namespace eQuantic.UI.Server;

/// <summary>
/// The switches of <see cref="UIOptions"/> as configuration says them, read from <see cref="UIOptions.SectionName"/>: one
/// property for each, of its name, null where configuration says nothing. An object of its own because the app's lambda
/// runs when <c>AddUI</c> is called, before there is a configuration to read: the options keep what the code said and
/// what configuration said apart, and answer the code's first.
/// </summary>
internal sealed class UISwitches
{
    public bool? ServerRendering { get; set; }

    public bool? HotReload { get; set; }

    public bool? PoweredByHeader { get; set; }

    public bool? LinkedShellStylesheet { get; set; }

    public bool? ServerAccountFormats { get; set; }
}
