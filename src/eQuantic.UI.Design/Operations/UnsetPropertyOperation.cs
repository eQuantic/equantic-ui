namespace eQuantic.UI.Design.Operations;

/// <summary><c>unsetProperty</c>: removes a property's value from the construction an origin names.</summary>
internal sealed class UnsetPropertyOperation : IDesignOperation
{
    public string Method => "unsetProperty";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.UnsetProperty(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"), Parameter.Required(parameters.Property, "property"));
}
