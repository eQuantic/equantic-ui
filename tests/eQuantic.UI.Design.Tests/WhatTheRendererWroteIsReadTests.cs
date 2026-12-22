using System.Diagnostics;
using FluentAssertions;

namespace eQuantic.UI.Design.Tests;

/// <summary>
/// What a frame's process left behind is read as a file of its own, of a size a frame has. The page's code runs in that
/// process and can put something else there, and the engine answers one request at a time: a read that never ends would
/// hold every request after it.
/// </summary>
public class WhatTheRendererWroteIsReadTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("eq-frame-").FullName;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private string At(string name) => Path.Combine(_directory, name);

    [Fact]
    public void AFileOfAFramesSize_IsReadWhole()
    {
        File.WriteAllBytes(At("frame.png"), [1, 2, 3]);

        PhotonRendererProcess.ReadWritten(At("frame.png")).Should().Equal(1, 2, 3);
    }

    [Fact]
    public void NothingThere_AnEmptyFile_AndOneTooLarge_AreNotAFrame()
    {
        File.WriteAllBytes(At("empty"), []);
        using (var large = File.Create(At("large"))) large.SetLength(PhotonRendererProcess.LargestFile + 1);

        PhotonRendererProcess.ReadWritten(At("missing")).Should().BeNull();
        PhotonRendererProcess.ReadWritten(At("empty")).Should().BeNull();
        PhotonRendererProcess.ReadWritten(At("large")).Should().BeNull();
    }

    [Fact]
    public async Task ALinkAndAPipe_AreNotRead()
    {
        // Windows gives an account neither without asking: a link needs a right of its own, and a pipe is not a file.
        if (OperatingSystem.IsWindows()) return;

        File.WriteAllBytes(At("elsewhere"), [1, 2, 3]);
        File.CreateSymbolicLink(At("link"), At("elsewhere"));
        using (var made = Process.Start("mkfifo", [At("pipe")])) await made.WaitForExitAsync();

        PhotonRendererProcess.ReadWritten(At("link")).Should().BeNull();
        File.Exists(At("pipe")).Should().BeTrue("the pipe was made, so what follows is about one");
        var read = Task.Run(() => PhotonRendererProcess.ReadWritten(At("pipe")));
        (await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(10)))).Should().BeSameAs(read, "nobody writes to it, so a read would never end");
        (await read).Should().BeNull();
    }
}
