using System;
using System.Threading;
using System.Threading.Tasks;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>
/// A page whose state holds a record with private fields and a struct with a public one. Hydration rebuilt each from
/// the payload's keys alone, so the record equalled no value built here and <c>Bump</c> answered NaN (#590). So did a
/// record that overrides a property its base keeps a value of (#2772).
/// </summary>
[Page("/crossing-private-state")]
public sealed class CrossingPrivateStatePage : StatefulComponent, IServerPrefetch
{
    private CrossingProduct _product = new(0, "");
    private CrossingSpot _position;
    private CrossingSquare _square = new() { Kind = "" };
    private CrossingCircle _circle = new(0);

    [ServerOnly]
    public Task PrefetchAsync(IServiceProvider services, CancellationToken cancellationToken)
    {
        _product = new CrossingProduct(1, "x");
        _position = new CrossingSpot { Y = 2 };
        _square = new CrossingSquare();
        _circle = new CrossingCircle(3);
        return Task.CompletedTask;
    }

    public override VisualNode Build(ComponentContext context)
    {
        var same = new CrossingProduct(1, "x");
        var copy = _product with { };
        var page = new Column();
        page.Add(new Text($"equal {_product == same} {_product.GetHashCode() == same.GetHashCode()}", TypeRole.BodyM));
        page.Add(new Text($"state {_product.Tag()} {copy.Bump()}", TypeRole.BodyM));
        page.Add(new Text($"position {_position.X} {_position.Y}", TypeRole.BodyM));
        page.Add(new Text($"square {_square == new CrossingSquare()} {_square.Kind}", TypeRole.BodyM));
        page.Add(new Text($"circle {_circle == new CrossingCircle(3)} {_circle.Kind} {_circle.Radius}", TypeRole.BodyM));
        return page;
    }
}
