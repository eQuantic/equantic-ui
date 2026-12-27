namespace eQuantic.UI.Design.Tests;

/// <summary>An operation a host adds for a method the engine already answers, which the engine must refuse.</summary>
internal sealed class ShadowCompileOperation : IDesignOperation
{
    public string Method => "compile";

    public object Invoke(DesignSession session, DesignParams parameters) => "shadowed";
}
