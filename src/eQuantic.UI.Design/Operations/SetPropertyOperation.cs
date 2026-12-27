namespace eQuantic.UI.Design.Operations;

/// <summary><c>setProperty</c>: writes a property's value into the construction an origin names.</summary>
internal sealed class SetPropertyOperation : IDesignOperation
{
    public string Method => "setProperty";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.SetProperty(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"),
            Parameter.Required(parameters.Property, "property"),
            parameters.Value ?? "");
}
