namespace eQuantic.UI.Design.Operations;

/// <summary><c>classify</c>: what may be done with the node an origin names: its tier.</summary>
internal sealed class ClassifyOperation : IDesignOperation
{
    public string Method => "classify";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Classify(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"));
}
