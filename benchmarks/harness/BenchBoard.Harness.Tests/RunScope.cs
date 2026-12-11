namespace BenchBoard.Harness.Tests;

/// <summary>A folder that exists for one test and is deleted after it.</summary>
public sealed class RunScope : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("benchboard-tests-").FullName;

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
