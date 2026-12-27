namespace eQuantic.UI.Design.Tests;

/// <summary>An operation a host adds: it answers <c>count</c> with the number of files in the project's compilation.</summary>
internal sealed class CountOperation : IDesignOperation
{
    public string Method => "count";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Compilation?.SyntaxTrees.Count() ?? throw new InvalidOperationException("initialize first");
}
