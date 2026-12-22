namespace eQuantic.UI.Server.Tests;

/// <summary>
/// Tests that set a variable of the PROCESS's environment run alone: every app a test starts reads the whole
/// environment into its configuration, so a variable set for one is read by the app another test is starting.
/// Each of these puts back the value it found.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessEnvironmentCollection
{
    public const string Name = "Process environment";
}
