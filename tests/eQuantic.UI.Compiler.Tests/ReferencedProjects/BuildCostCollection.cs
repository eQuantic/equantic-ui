using Xunit;

namespace eQuantic.UI.Compiler.Tests.ReferencedProjects;

/// <summary>
/// The build cost tests run ALONE (#2207). Each holds a build's time to twice its record, and xunit runs test classes side
/// by side: in the whole compiler suite the formula package's cold build read 3136 ms against a record of 964, and 1398 ms
/// alone on the same binaries. A time measured beside three thousand other tests measures them too, as the native track's
/// perf harness found (<c>PerfHarnessCollection</c>, #290).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class BuildCostCollection
{
    public const string Name = "Build cost";
}
