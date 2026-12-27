namespace eQuantic.UI.Design.Tests;

/// <summary>Tests that take the process's thread pool for themselves, which every other test of the assembly runs on: these
/// run alone.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessPoolCollection
{
    public const string Name = "The process's thread pool";
}
