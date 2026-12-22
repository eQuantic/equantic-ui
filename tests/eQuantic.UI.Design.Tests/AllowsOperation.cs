namespace eQuantic.UI.Design.Tests;

/// <summary>An operation a host adds that takes a path of its own, in <c>file</c>, and asks whether it may be read.</summary>
internal sealed class AllowsOperation : IDesignOperation
{
    public string Method => "allows";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Allows(parameters.Arguments?["file"].GetString());
}
