namespace eQuantic.UI.Design.Operations;

/// <summary><c>renderNative</c>: one Photon frame of the page in the buffer, drawn by a child process.</summary>
internal sealed class RenderNativeOperation : IDesignOperation
{
    public string Method => "renderNative";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.RenderNative(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "",
            parameters.Width ?? 390,
            parameters.Height ?? 844,
            parameters.Density);
}
