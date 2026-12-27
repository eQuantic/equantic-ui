namespace eQuantic.UI.Design.Operations;

/// <summary><c>insertChild</c>: inserts a palette entry's snippet into a list.</summary>
internal sealed class InsertChildOperation : IDesignOperation
{
    public string Method => "insertChild";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.InsertChild(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "", Parameter.Required(parameters.Origin, "origin"),
            parameters.Index ?? 0,
            Parameter.Required(parameters.Snippet, "snippet"),
            parameters.List);
}
