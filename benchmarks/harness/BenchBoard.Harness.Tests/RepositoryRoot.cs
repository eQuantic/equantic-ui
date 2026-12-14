namespace BenchBoard.Harness.Tests;

/// <summary>The checkout the tests run in, found from where the tests run: the folder that holds <c>benchmarks/</c>.</summary>
public sealed class RepositoryRoot
{
    public string Path { get; }

    public RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(System.IO.Path.Combine(directory.FullName, "benchmarks", "harness")))
        {
            directory = directory.Parent;
        }

        Path = directory?.FullName ?? throw new InvalidOperationException("The tests did not run inside the repository.");
    }
}
