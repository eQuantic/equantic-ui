using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

public class AppReferencesTests
{
    /// <summary>
    /// The framework's assemblies are read from the folder, by name, and none is named by a type here: naming one loads
    /// it, and a list of what is loaded would then hold it too.
    /// </summary>
    [Fact]
    public void TheList_HoldsEveryAssemblyOfTheFrameworkThisProjectReferences_LoadedOrNot()
    {
        var directory = Directory.CreateTempSubdirectory("eq-refs-").FullName;
        try
        {
            var listed = File.ReadAllLines(AppReferences.WriteTo(directory)).Select(Path.GetFileName).ToArray();

            var beside = Directory.EnumerateFiles(AppContext.BaseDirectory, "eQuantic.UI.*.dll").Select(Path.GetFileName).ToArray();
            beside.Should().Contain("eQuantic.UI.Components.dll");
            listed.Should().Contain(beside);
            listed.Should().OnlyHaveUniqueItems("the Photon renderer reads the list by assembly name");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
