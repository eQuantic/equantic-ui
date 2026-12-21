namespace eQuantic.UI.Design;

/// <summary>What a host may set on the engine, through <c>AddDesignEngine(options => …)</c> or configuration.</summary>
public sealed class DesignEngineOptions
{
    /// <summary>
    /// The Photon renderer's assembly, <c>eqphoton.dll</c>, which the engine starts once per native frame. When it
    /// is not set, the engine looks for <c>eqphoton/eqphoton.dll</c> beside its own assembly, where the package
    /// puts it in a consuming app's output, then for <c>eqphoton.dll</c> beside it, where the stdio host has it.
    /// </summary>
    public string? PhotonRenderer { get; set; }
}
