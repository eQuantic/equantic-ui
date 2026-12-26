namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>An interface with a member of its own that a class has without writing it, on <see cref="CrossingGivenPage"/>.</summary>
public interface ICrossingDescribed
{
    string Name { get; }

    string Describe() => "a " + Name;
}
