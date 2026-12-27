namespace eQuantic.UI.Design.Operations;

/// <summary><c>moveChild</c>: moves a node one place up or down among its siblings.</summary>
internal sealed class MoveChildOperation : IDesignOperation
{
    public string Method => "moveChild";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.MoveChild(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"), parameters.Delta ?? 0);
}
