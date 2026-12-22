namespace eQuantic.UI.Design.Operations;

/// <summary><c>palette</c>: the components a list accepts, or the values a list of data takes.</summary>
internal sealed class PaletteOperation : IDesignOperation
{
    public string Method => "palette";

    public object Invoke(DesignSession session, DesignParams parameters) =>
        session.Palette(parameters.Path, parameters.Text, parameters.Origin, parameters.List);
}
