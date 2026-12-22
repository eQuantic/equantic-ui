using System;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// What every view of a sheet the app places over a controller shares, the grid and its bars alike (#2246): the
/// controller it shows, a build again at every refresh of it while the view is mounted, and the controller and the
/// configuration a parent's next build hands it, adopted in place. Each view declared this itself, four times over,
/// because a component's twin could not carry a base class of its own until #2246.
/// </summary>
public abstract class SheetView : StatefulComponent
{
    /// <summary>Listens to the controller while the view is mounted, and builds again at every refresh.</summary>
    private readonly SheetSubscription _subscription;

    /// <summary>A view of <paramref name="controller"/>. <paramref name="joined"/> and <paramref name="left"/> are told
    /// when a mounted view starts and stops listening to a controller, for a view the controller counts.</summary>
    protected SheetView(SheetController controller, Action<SheetController>? joined = null, Action<SheetController>? left = null)
    {
        Controller = controller;
        Rebuild = () => SetState(() => { });
        _subscription = new SheetSubscription(Rebuild, joined, left);
    }

    /// <summary>The controller this view shows.</summary>
    public SheetController Controller { get; private set; }

    /// <summary>What a refresh of the controller does here: build again, as one delegate.</summary>
    protected Action Rebuild { get; }

    public override void AdoptConfig(UiComponent next)
    {
        if (next is not SheetView fresh || !Adopts(fresh)) return;
        _subscription.Follow(fresh.Controller);
        Controller = fresh.Controller;
    }

    /// <summary>Whether <paramref name="fresh"/>, a parent's next configuration, is one of this view's own kind, which
    /// the view then keeps to read its settings from.</summary>
    protected abstract bool Adopts(SheetView fresh);

    protected override void OnMount() => _subscription.Listen(Controller);

    protected override void OnUnmount() => _subscription.Listen(null);
}
