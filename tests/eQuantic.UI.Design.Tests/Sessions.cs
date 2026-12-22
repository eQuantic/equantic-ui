using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design.Tests;

/// <summary>Sessions the tests build without a host.</summary>
internal static class Sessions
{
    /// <summary>A session whose caller is the machine's own user, as the stdio host's is: any path may be named.</summary>
    public static DesignSession AnyPath() => new(Options.Create(new DesignEngineOptions { AllowAnyPath = true }));
}
