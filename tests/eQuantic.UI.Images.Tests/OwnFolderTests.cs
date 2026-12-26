namespace eQuantic.UI.Images.Tests;

/// <summary>
/// The folder the copies are kept in when the app names none is the app's alone. Every user of a Linux machine shares the
/// temporary folder: two apps run by two users met in one parent, which the second could not write to, and a folder somebody
/// else had made would have been served from.
/// </summary>
public sealed class OwnFolderTests : IDisposable
{
    private readonly string _temporary = Directory.CreateTempSubdirectory("equantic-own-folder-").FullName;

    public void Dispose() => Directory.Delete(_temporary, true);

    [Fact]
    public void TheFolder_IsNamedAfterTheUserAndTheApp_AndIsTheSameNextTime()
    {
        var folder = OwnFolder.Of("Shop/Web", _temporary);

        folder.Should().Be(Path.Combine(_temporary, $"equantic-images-{Environment.UserName}", "Shop-Web"));
        Directory.Exists(folder).Should().BeTrue();
        OwnFolder.Of("Shop/Web", _temporary).Should().Be(folder);
    }

    [Fact]
    public void NobodyElse_CanOpenIt()
    {
        if (OperatingSystem.IsWindows()) return;

        var folder = OwnFolder.Of("Shop", _temporary)!;

        File.GetUnixFileMode(Path.GetDirectoryName(folder)!).Should()
            .Be(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    [Fact]
    public void AFolderOpenToOthers_IsNotUsed()
    {
        if (OperatingSystem.IsWindows()) return;
        var root = Directory.CreateDirectory(Path.Combine(_temporary, $"equantic-images-{Environment.UserName}")).FullName;
        File.SetUnixFileMode(root, File.GetUnixFileMode(root) | UnixFileMode.OtherWrite);

        OwnFolder.Of("Shop", _temporary).Should().BeNull();
    }

    [Fact]
    public void ALinkToAnotherFolder_IsNotUsed()
    {
        if (OperatingSystem.IsWindows()) return;
        var elsewhere = Directory.CreateDirectory(Path.Combine(_temporary, "elsewhere"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        Directory.CreateSymbolicLink(Path.Combine(_temporary, $"equantic-images-{Environment.UserName}"), elsewhere.FullName);

        OwnFolder.Of("Shop", _temporary).Should().BeNull();
    }
}
