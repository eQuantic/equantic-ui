namespace eQuantic.UI.Primitives;

/// <summary>
/// What a <see cref="Hero"/>'s <c>shuttle</c> builder is handed on each frame of a flight (#1561): how far it is, the
/// size of the box it draws in, and the two Heroes' pictures. Flutter's <c>flightShuttleBuilder</c>.
/// </summary>
/// <param name="Progress">How far the flight is, from 0 at the place the Hero left to 1 at the place it arrives at, with
/// the motion's curve in it: the number its <see cref="FlightPath"/> is read at.</param>
/// <param name="Size">The size of the box in flight at this frame.</param>
/// <param name="From">The picture of the Hero that left, as it was last drawn, covering the box it is laid out in.</param>
/// <param name="To">The picture of the Hero that arrives, covering the box it is laid out in. The builder that answers
/// it alone draws what a flight with no builder draws.</param>
[TwinIsTranspiled]
public readonly record struct HeroShuttle(double Progress, Size Size, VisualNode From, VisualNode To);
