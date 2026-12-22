namespace eQuantic.UI.Design.Tests;

/// <summary>An operation a host adds whose arguments the protocol does not declare: a component's name and a flag.</summary>
internal sealed class ExtractOperation : IDesignOperation
{
    public string Method => "extract";

    public object Invoke(DesignSession session, DesignParams parameters)
    {
        var arguments = parameters.Arguments ?? throw new InvalidOperationException("no arguments");
        return $"{arguments["componentName"].GetString()}:{arguments["keepState"].GetBoolean()}";
    }
}
