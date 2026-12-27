namespace eQuantic.UI.Design;

/// <summary>What a host may set on the engine, through <c>AddDesignEngine(options => …)</c> or configuration.</summary>
public sealed class DesignEngineOptions
{
    /// <summary>
    /// The Photon renderer's assembly, <c>eqphoton.dll</c>, which the engine starts once per native frame. When it
    /// is not set, the engine looks for <c>eqphoton/eqphoton.dll</c> beside its own assembly, where the package
    /// puts it in a consuming app's output, then for <c>eqphoton.dll</c> beside it, where the stdio host has it.
    /// In a single-file app the engine's assembly has no place of its own, and the app's directory stands for it.
    /// </summary>
    public string? PhotonRenderer { get; set; }

    /// <summary>
    /// How long the process that draws a native frame has, from its start to its end: ten seconds unless a host says
    /// otherwise. A page's <c>Build()</c> may never return, so a frame that is not drawn by then is refused with a reason
    /// and its process is ended. The time is the clock's and covers starting .NET, so a server that shares its machine
    /// with heavy work gives more. A session given none, or more than a wait can hold, is not built.
    /// </summary>
    public TimeSpan FrameDeadline { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// The directories a request may name. Every path a request carries (the project's directory, its reference list,
    /// its generated sources, its runtime manifest, the file being edited, each open buffer, and the file each origin
    /// names) must lie inside one of them, or the engine refuses the request before it reads anything. A server that
    /// hosts the engine names its workspaces here: its callers are not the machine's own user.
    /// <para>
    /// The assemblies a reference list names are read where they are, since a package's live in NuGet's cache, outside any
    /// project: the list is what has to lie inside a root.
    /// </para>
    /// <para>
    /// They hold the paths a request names, and not the code it carries. A caller who may ask for a native frame sends the
    /// C# that draws it, which runs in a process of its own with the server's account and reads what that account reads.
    /// A server lets nobody it does not trust ask for one outside an environment isolated for them.
    /// </para>
    /// <para>
    /// Paths are compared once made absolute. A link inside a root that leads outside it is followed, so a host that
    /// runs projects it does not trust still isolates each one in an environment of its own.
    /// </para>
    /// </summary>
    public IList<string> Roots { get; } = new List<string>();

    /// <summary>
    /// Lets a request name any path, for a host whose caller is the machine's own user, as the stdio host the VS Code
    /// extension starts is. An engine with neither <see cref="Roots"/> nor this is not built.
    /// </summary>
    public bool AllowAnyPath { get; set; }
}
