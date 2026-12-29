using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>The notices are a process-wide channel with one sink, so the classes that set it never run beside each
/// other. A notice another class causes may still arrive, and each test keeps the ones it asked for.</summary>
[CollectionDefinition(Name)]
public sealed class DevelopmentNoticesCollection
{
    public const string Name = "The development notices' sink";
}
