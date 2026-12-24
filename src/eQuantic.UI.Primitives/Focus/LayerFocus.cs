namespace eQuantic.UI.Primitives;

/// <summary>What the <see cref="FocusManager"/> keeps of a modal layer while it is open (#1899): the stop that had the
/// focus when it opened, which gets it back, and the stop the layer starts on.</summary>
[TwinIsTranspiled]
internal sealed class LayerFocus
{
    /// <param name="scope">The scope the layer is.</param>
    public LayerFocus(FocusScopeNode scope) => Scope = scope;

    /// <summary>The scope the layer is.</summary>
    public FocusScopeNode Scope { get; }

    /// <summary>Whether the focus was reported since the layer opened, which is when the opener is recorded.</summary>
    public bool Recorded { get; set; }

    /// <summary>Whether the pass that opened the layer is done with it: until then it may take over the opener of one that
    /// closed in the same pass.</summary>
    public bool Placed { get; set; }

    /// <summary>Whether the layer is on screen in the frame, which <see cref="ModalLayer.OnScreen"/> says.</summary>
    public bool OnScreen { get; set; }

    /// <summary>The position that had the focus when the layer opened, or null when none outside the layer had it.</summary>
    public object? Opener { get; set; }

    /// <summary>How many stops Tab reached beneath the layer came before the opener, or -1 when it was no stop.</summary>
    public int Place { get; set; } = -1;

    /// <summary>The layer the opener stood in, or null for the page.</summary>
    public FocusScopeNode? Beneath { get; set; }

    /// <summary>The position an ask of the app chose for the layer to start on, until the focus is inside it.</summary>
    public object? Start { get; set; }

    /// <summary>The node in the layer whose autofocus was passed over because another layer stood over this one, until the
    /// focus is inside it.</summary>
    public FocusNode? Autofocus { get; set; }

    /// <summary>Whether the focus has been inside the layer while it was the one on top.</summary>
    public bool Entered { get; private set; }

    /// <summary>The focus is inside the layer, which is on top: where it starts is settled.</summary>
    public void Enter()
    {
        Entered = true;
        Start = null;
        Autofocus = null;
    }

    /// <summary>Takes over the opener of <paramref name="closed"/>, a layer that closed and stood beneath this one or in
    /// its place.</summary>
    public void TakeOver(LayerFocus closed)
    {
        Opener = closed.Opener;
        Place = closed.Place;
        Beneath = closed.Beneath;
    }
}
