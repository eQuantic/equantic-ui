namespace eQuantic.UI.Server;

/// <summary>
/// Nothing to bind: the options type whose validation, run at start, refuses an app whose configuration still
/// holds the root the SDK's sections left, <c>EQuantic</c> (#2375). See <see cref="RetiredConfigurationRootValidator"/>.
/// </summary>
internal sealed class RetiredConfigurationRootOptions;
