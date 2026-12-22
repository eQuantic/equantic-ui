namespace eQuantic.UI.Design.Operations;

/// <summary><c>removeAt</c>: removes the element at a place of a named list.</summary>
internal sealed class RemoveAtOperation : IDesignOperation
{
    public string Method => "removeAt";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.RemoveAt(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"),
            Parameter.Required(parameters.List, "list"),
            parameters.Index ?? 0);
}
