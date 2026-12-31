using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// Sessions the tests build without a host. Each has more time for a native frame than any machine takes, so a test
/// decides on the frame and never on how busy the machine is (#3173).
/// </summary>
internal static class Sessions
{
    /// <summary>The time for a frame no busy machine reaches: a test that hangs is ended by its run, and says so there.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    /// <summary>A session whose caller is the machine's own user, as the stdio host's is: any path may be named.</summary>
    public static DesignSession AnyPath() => With(options => options.AllowAnyPath = true);

    /// <summary>A session that reaches <paramref name="root"/> alone, as a server's does.</summary>
    public static DesignSession Within(string root) => With(options => options.Roots.Add(root));

    /// <summary>A session with what <paramref name="configure"/> sets, its frame's time among it when that is what the
    /// test is about.</summary>
    public static DesignSession With(Action<DesignEngineOptions> configure)
    {
        var options = new DesignEngineOptions { FrameDeadline = Patience };
        configure(options);
        return new DesignSession(Options.Create(options));
    }
}
