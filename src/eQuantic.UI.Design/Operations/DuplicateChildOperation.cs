namespace eQuantic.UI.Design.Operations;

/// <summary><c>duplicateChild</c>: writes a copy of a node beside it.</summary>
internal sealed class DuplicateChildOperation : IDesignOperation
{
    public string Method => "duplicateChild";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.DuplicateChild(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"));
}
