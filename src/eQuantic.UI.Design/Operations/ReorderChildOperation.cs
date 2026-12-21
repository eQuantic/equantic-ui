namespace eQuantic.UI.Design.Operations;

/// <summary><c>reorderChild</c>: moves a node to a place among its siblings.</summary>
internal sealed class ReorderChildOperation : IDesignOperation
{
    public string Method => "reorderChild";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.ReorderChild(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"), parameters.Index ?? 0);
}
