namespace eQuantic.UI.Primitives;

/// <summary>
/// Whether a run on a curve stops at its end or starts again (#1559): Flutter's <c>AnimationController.repeat</c>,
/// with and without <c>reverse</c>.
/// </summary>
public enum AnimationRepeat : byte
{
    /// <summary>The run stops at its end.</summary>
    None = 0,

    /// <summary>At its end the run starts again from its start.</summary>
    Restart = 1,

    /// <summary>At its end the run goes back to its start, and then forth again.</summary>
    Reverse = 2,
}
