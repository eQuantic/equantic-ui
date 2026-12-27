namespace eQuantic.UI.Compiler.Services;

/// <summary>What answers a capability of the SDK's in the browser, as the app's registrations say (#2967).</summary>
/// <param name="Registration">The app's registration, whose class the browser builds, or null where the browser's own class
/// answers.</param>
/// <param name="Refusal">Why the build cannot tell which of the app's answers, with what to write instead, or null.</param>
internal sealed record CapabilityAnswer(ServiceRegistration? Registration, string? Refusal)
{
    /// <summary>The browser's own class: the app registers none, or none the browser may run.</summary>
    public static readonly CapabilityAnswer TheBrowsers = new(null, null);
}
