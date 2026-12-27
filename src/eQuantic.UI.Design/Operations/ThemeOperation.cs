namespace eQuantic.UI.Design.Operations;

/// <summary><c>theme</c>: the theme the preview hands the page, as the served page would.</summary>
internal sealed class ThemeOperation : IDesignOperation
{
    public string Method => "theme";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Theme();
}
