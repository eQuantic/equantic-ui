using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>The card of a parcel, whose code the base's <c>Build</c> reaches.</summary>
public sealed class CrossingParcelCard(CrossingParcel parcel) : CrossingCardBase
{
    protected override VisualNode Body() => new Text($"card {parcel.Told()}", TypeRole.BodyM);
}
