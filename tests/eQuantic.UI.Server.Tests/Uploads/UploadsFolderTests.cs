using FluentAssertions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server.Tests.Uploads;

/// <summary>
/// The folder the uploads are kept in is the account's that runs the app: a Linux machine has one temporary
/// folder for every account, and what people sent was readable there by all of them (#3009).
/// </summary>
public sealed class UploadsFolderTests : IDisposable
{
    private const UnixFileMode OwnerOnly = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    private const UnixFileMode Shared = OwnerOnly | UnixFileMode.GroupRead | UnixFileMode.GroupExecute
        | UnixFileMode.OtherRead | UnixFileMode.OtherExecute;

    /// <summary>An app no other test and no other run is, so its default folder is this test's alone.</summary>
    private readonly Host _host = new($"Uploads:{Guid.NewGuid():N}", Directory.CreateTempSubdirectory("eq-uploads-content-").FullName);

    private string Default => FolderUploadStorage.FolderOf(new UploadsOptions(), _host);

    public void Dispose()
    {
        if (new DirectoryInfo(Default) is { LinkTarget: not null } link) link.Delete();
        else if (Directory.Exists(Default)) Directory.Delete(Default, recursive: true);
        Directory.Delete(_host.ContentRootPath, recursive: true);
    }

    [Fact]
    public void WithNoFolderNamed_ItIsTheAccountsAndTheApps_InTheTemporaryFolderItself()
    {
        var folder = Storage(null).Folder;

        Path.GetDirectoryName(folder).Should().Be(Path.TrimEndingDirectorySeparator(Path.GetTempPath()));
        Path.GetFileName(folder).Should().Contain(Environment.UserName).And.EndWith(_host.ApplicationName[^32..]);
        Directory.Exists(folder).Should().BeTrue();
        IsPrivate(folder);
    }

    [Fact]
    public void TheFolderAnEarlierRunLeftOpen_IsClosed()
    {
        Directory.CreateDirectory(Default);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Default, Shared);

        IsPrivate(Storage(null).Folder);
    }

    [Fact]
    public void AFolderTheAppNames_IsCreatedPrivate()
    {
        var folder = Storage("kept/uploads").Folder;

        folder.Should().Be(Path.Combine(_host.ContentRootPath, "kept", "uploads"));
        IsPrivate(folder);
    }

    [Fact]
    public void AFolderTheAppNames_ThatIsThere_KeepsThePermissionsItHas()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_host.ContentRootPath, "uploads")).FullName;
        if (OperatingSystem.IsWindows()) return;
        File.SetUnixFileMode(folder, Shared);

        Storage("uploads");

        File.GetUnixFileMode(folder).Should().Be(Shared);
    }

    [Fact]
    public void ADefaultFolderThatIsNotTheAccountsOwn_StopsTheApp_NamingTheSetting()
    {
        // Windows asks for a privilege to make a link, and its temporary folder is the account's own.
        if (OperatingSystem.IsWindows()) return;
        var elsewhere = Directory.CreateDirectory(Path.Combine(_host.ContentRootPath, "elsewhere")).FullName;
        File.SetUnixFileMode(elsewhere, Shared);
        Directory.CreateSymbolicLink(Default, elsewhere);

        var start = () => Storage(null);

        start.Should().Throw<InvalidOperationException>().WithMessage($"*{Default}*Eq:Uploads:Folder*not this account's own*");
        File.GetUnixFileMode(elsewhere).Should().Be(Shared);
    }

    private FolderUploadStorage Storage(string? folder) =>
        new(Options.Create(new UploadsOptions { Folder = folder }), _host, NullLogger<FolderUploadStorage>.Instance);

    private static void IsPrivate(string folder)
    {
        if (!OperatingSystem.IsWindows()) File.GetUnixFileMode(folder).Should().Be(OwnerOnly);
    }

    private sealed class Host(string name, string contentRoot) : IHostEnvironment
    {
        public string ApplicationName { get; set; } = name;

        public string EnvironmentName { get; set; } = Environments.Production;

        public string ContentRootPath { get; set; } = contentRoot;

        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
