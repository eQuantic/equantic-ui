using eQuantic.UI.Primitives;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A base that reads its parameter in an initializer alone, and names it twice more without reading it: as an
/// argument's name, and in <c>nameof</c>. C# keeps no field for it.</summary>
public abstract class CrossingGreeting(string name) : StatelessComponent
{
    private readonly string _name = name + "!";

    protected string Greeted => Say(name: _name) + nameof(name);

    private static string Say(string name) => "<" + name + ">";
}
