namespace eQuantic.UI.Compiler.Services;

/// <summary>When a registration runs, beside <c>AddUI</c>, which registers the SDK's own answer for each capability with a
/// <c>TryAdd…</c>. An app's <c>TryAdd…</c> counts only when it runs first; its <c>Add…</c> counts whenever it runs.</summary>
internal enum RegistrationTurn
{
    /// <summary>Before <c>AddUI</c>, or in an app that never calls it.</summary>
    First,

    /// <summary>After <c>AddUI</c>, in the same body.</summary>
    After,

    /// <summary>In another body than <c>AddUI</c>'s call, whose place among the calls the build does not follow.</summary>
    Unknown,
}
