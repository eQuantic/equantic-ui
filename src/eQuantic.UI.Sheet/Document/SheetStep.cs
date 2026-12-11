namespace eQuantic.UI.Sheet;

/// <summary>
/// A step of the document: the writes made while it is open (a commit, a paste, a fill, a clear, an insert, an undo)
/// are collected, and the calculator recalculates what follows them ONCE when the step ends, in the order it answers,
/// instead of once per cell written. Begun by <see cref="SheetDocument.BeginStep"/>, ended by disposing it; steps
/// nest, and only the outermost one recalculates.
/// </summary>
public sealed class SheetStep : IDisposable
{
    private readonly SheetDocument _document;
    private bool _ended;

    internal SheetStep(SheetDocument document)
    {
        _document = document;
    }

    /// <summary>Ends the step, and with the outermost one recalculates. Ending it twice does nothing.</summary>
    public void Dispose()
    {
        if (_ended) return;
        _ended = true;
        _document.EndStep();
    }
}
