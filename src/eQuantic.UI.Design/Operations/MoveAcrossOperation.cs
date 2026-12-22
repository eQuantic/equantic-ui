namespace eQuantic.UI.Design.Operations;

/// <summary><c>moveAcross</c>: moves a node into another container's list.</summary>
internal sealed class MoveAcrossOperation : IDesignOperation
{
    public string Method => "moveAcross";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.MoveAcross(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"),
            Parameter.Required(parameters.Target, "target"),
            parameters.Index ?? 0);
}
