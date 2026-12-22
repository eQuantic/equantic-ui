namespace eQuantic.UI.Design.Operations;

/// <summary><c>inspect</c>: the node an origin names: its component, its properties and its lists.</summary>
internal sealed class InspectOperation : IDesignOperation
{
    public string Method => "inspect";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Inspect(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin")) ?? (object)"";
}
