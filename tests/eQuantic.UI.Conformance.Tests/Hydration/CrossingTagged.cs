using System;

namespace eQuantic.UI.Conformance.Tests.Hydration;

/// <summary>A class with a key its constructor draws, beside a collection of the app's own.</summary>
public sealed class CrossingTagged
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public CrossingTags Tags { get; } = new();
}
