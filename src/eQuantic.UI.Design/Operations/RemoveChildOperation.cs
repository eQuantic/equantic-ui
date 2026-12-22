namespace eQuantic.UI.Design.Operations;

/// <summary><c>removeChild</c>: removes a node from its parent's list.</summary>
internal sealed class RemoveChildOperation : IDesignOperation
{
    public string Method => "removeChild";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.RemoveChild(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"));
}
