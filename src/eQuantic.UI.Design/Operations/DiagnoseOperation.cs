namespace eQuantic.UI.Design.Operations;

/// <summary><c>diagnose</c>: the buffer's diagnostics, as the compiler and eqc see it.</summary>
internal sealed class DiagnoseOperation : IDesignOperation
{
    public string Method => "diagnose";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Diagnose(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "");
}
