namespace eQuantic.UI.Primitives;

/// <summary>
/// A modal, open layer of a frame, as a realizer hands it to the <see cref="FocusManager"/> (#1899): a dialog, a sheet, a
/// drawer. The manager compares a frame's layers with the last one's: a layer it did not know has opened and takes the
/// focus, and one that is no longer handed over has closed and gives it back.
/// </summary>
/// <param name="Scope">The scope the layer is, which stands in the chain of each stop under it. The realizer keeps one for
/// as long as the layer stays, since it is what the manager knows the layer by.</param>
/// <param name="Position">Where the layer itself is, which holds the focus while it has no stop: the layer's own element
/// on the web, null on Photon, which clears the focus.</param>
/// <param name="OnScreen">Whether the layer is shown now. One in an adaptive arm the window hides is still open, keeps
/// what it recorded, and holds no focus (#1185).</param>
[TwinIsTranspiled]
public readonly record struct ModalLayer(FocusScopeNode Scope, object? Position, bool OnScreen);
