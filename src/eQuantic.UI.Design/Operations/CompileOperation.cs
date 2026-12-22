namespace eQuantic.UI.Design.Operations;

/// <summary><c>compile</c>: the page in the buffer compiled to its module, bundled with what it imports.</summary>
internal sealed class CompileOperation : IDesignOperation
{
    public string Method => "compile";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Compile(Parameter.Required(parameters.Path, "path"), parameters.Text ?? "");
}
