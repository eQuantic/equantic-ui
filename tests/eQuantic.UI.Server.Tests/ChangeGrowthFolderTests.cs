namespace eQuantic.UI.Server.Tests;

/// <summary>
/// The base commit's eqc is built in a folder reached through no link (#2438). On macOS the temporary folder is a link,
/// and a build started on a project through it lost the project's references at restore: the base commit's eqc did not
/// compile, and the runtime's budget failed on a Mac for every branch that changes a file eqc is built from.
/// </summary>
public class ChangeGrowthFolderTests
{
    [Fact]
    public void TheFolderTheBaseIsBuiltIn_IsReachedThroughNoLink()
    {
        var folder = ChangeGrowth.TemporaryFolder("eq-runtime-base-");
        try
        {
            Prefixes(folder).Where(path => new DirectoryInfo(path).LinkTarget is not null).Should().BeEmpty(
                $"{folder} is where the base commit's eqc is built, and a build through a link resolves the project's "
                + "references elsewhere, which NuGet's restore then drops");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Fact]
    public void APathThroughALink_ResolvesToWhereTheLinkLeads()
    {
        var real = ChangeGrowth.TemporaryFolder("eq-link-target-");
        var link = real + "-link";
        try
        {
            Directory.CreateDirectory(Path.Combine(real, "inner"));
            try
            {
                Directory.CreateSymbolicLink(link, real);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return; // A Windows account without the right to make links: nothing to resolve.
            }
            ChangeGrowth.Resolved(Path.Combine(link, "inner")).Should().Be(Path.Combine(real, "inner"),
                "the link is resolved where it stands on the path, and what follows it is kept");
        }
        finally
        {
            if (Directory.Exists(link)) Directory.Delete(link);
            Directory.Delete(real, recursive: true);
        }
    }

    /// <summary><paramref name="path"/> and every folder above it, up to its root.</summary>
    private static IEnumerable<string> Prefixes(string path)
    {
        for (var current = path; current is not null; current = Path.GetDirectoryName(current))
            yield return current;
    }
}
