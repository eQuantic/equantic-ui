using System;
using eQuantic.UI.Sheet;

namespace eQuantic.UI.Spreadsheets;

/// <summary>
/// What a view of a sheet holds to stay current: while the view is mounted it listens to its controller's
/// <see cref="SheetController.Refreshed"/>, and to no other, and builds again when the sheet refreshes. The
/// grid, the formula bar, the name box and the status bar are views of one controller, so a key in one changes
/// what every other shows, and the rule for which controller a view listens to, and for letting go of the one
/// before it, is here once.
/// <para>
/// A component holds one as a field and tells it what the component's lifecycle tells it: it listens on mount,
/// stops on unmount, and follows a controller a parent that built again moved it to, but only while it is
/// listening, since an instance that is not mounted listens to nothing.
/// </para>
/// </summary>
internal sealed class SheetSubscription
{
    private readonly Action _rebuild;
    private readonly Action<SheetController>? _joined;
    private readonly Action<SheetController>? _left;

    /// <summary>The controller listened to now, or null.</summary>
    private SheetController? _listening;

    /// <param name="rebuild">What a refresh does: build the view again, as one delegate, so what is subscribed is
    /// exactly what is unsubscribed.</param>
    /// <param name="joined">What the view does on a controller it has begun to listen to, besides being built by
    /// it, or null.</param>
    /// <param name="left">What it does on one it has stopped listening to, or null.</param>
    public SheetSubscription(Action rebuild, Action<SheetController>? joined = null, Action<SheetController>? left = null)
    {
        _rebuild = rebuild;
        _joined = joined;
        _left = left;
    }

    /// <summary>Listens to <paramref name="controller"/>, and stops listening to the one before it; null stops.</summary>
    public void Listen(SheetController? controller)
    {
        if (ReferenceEquals(_listening, controller)) return;
        if (_listening is not null)
        {
            _listening.Refreshed -= _rebuild;
            _left?.Invoke(_listening);
        }
        _listening = controller;
        if (controller is null) return;
        controller.Refreshed += _rebuild;
        _joined?.Invoke(controller);
    }

    /// <summary>Moves to <paramref name="controller"/> where it is listening to another, and does nothing where
    /// it is not listening at all.</summary>
    public void Follow(SheetController controller)
    {
        if (_listening is not null) Listen(controller);
    }
}
