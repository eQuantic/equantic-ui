using System.IO.Compression;
using System.Text;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// The modules of the runtime's set are compressed once, by the build that wrote them (#2338). The best Brotli quality
/// costs seconds over the whole set and the Server is built on every hot reload's start, so a build compresses only what
/// has no copy of its own yet, and what it leaves is always the module it stands for (#361).
/// </summary>
public sealed class CompressedRuntimeSetTests : IDisposable
{
    private static readonly string Core = string.Concat(Enumerable.Range(0, 400).Select(at => $"export const value{at} = {at * 7};\n"));

    private readonly string _root = Directory.CreateTempSubdirectory("eq-compressed-set-").FullName;
    private readonly string _served;
    private readonly string _compressed;

    public CompressedRuntimeSetTests()
    {
        _served = Path.Combine(_root, "served");
        _compressed = Path.Combine(_root, "compressed");
        Directory.CreateDirectory(Path.Combine(_served, "chunks"));
        File.WriteAllText(Path.Combine(_served, "runtime.js"), Core);
        File.WriteAllText(Path.Combine(_served, "chunks", "shared-1.js"), "export const shared = 'one';\n");
        File.WriteAllText(Path.Combine(_served, "runtime.js.map"), "{}");
        File.WriteAllText(Path.Combine(_served, "runtime.modules.json"), "{}");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void EachModule_IsCompressedInBothEncodings_AtItsPathInTheSet_AndNothingElseIs()
    {
        CompressedRuntimeSet.Write(_served, _compressed).Should().Be(4);

        Files().Should().BeEquivalentTo("br/runtime.js", "br/chunks/shared-1.js", "gzip/runtime.js", "gzip/chunks/shared-1.js");
        Decoded("br/runtime.js").Should().Be(Core);
        Decoded("gzip/runtime.js").Should().Be(Core);
        new FileInfo(Copy("br/runtime.js")).Length.Should().Be(AtItsBest(Core), "a module is compressed at Brotli's best quality");
    }

    [Fact]
    public void ASecondBuild_CompressesNothingAgain_AndLeavesEveryCopyAsItWas()
    {
        CompressedRuntimeSet.Write(_served, _compressed);
        var longAgo = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var file in Files()) File.SetLastWriteTimeUtc(Copy(file), longAgo);

        CompressedRuntimeSet.Write(_served, _compressed).Should().Be(0);

        Files().Should().OnlyContain(file => File.GetLastWriteTimeUtc(Copy(file)) == longAgo);
    }

    /// <summary>The copy of the module that stood under the name before is no copy of this one, however new it is.</summary>
    [Fact]
    public void AModuleThatChanged_IsCompressedAgain_ThoughItsOldCopyIsNewer()
    {
        CompressedRuntimeSet.Write(_served, _compressed);
        File.WriteAllText(Path.Combine(_served, "runtime.js"), Core.Replace("value1 ", "other1 "));
        File.SetLastWriteTimeUtc(Copy("br/runtime.js"), DateTime.UtcNow.AddHours(1));

        CompressedRuntimeSet.Write(_served, _compressed).Should().Be(2, "one module changed, and it has two copies");

        Decoded("br/runtime.js").Should().Contain("other1").And.NotContain("value1 ");
        Decoded("gzip/runtime.js").Should().Contain("other1").And.NotContain("value1 ");
    }

    /// <summary>What a build stopped while it wrote leaves: a copy cut short, an empty one, and bytes that are neither.</summary>
    [Theory]
    [InlineData("half")]
    [InlineData("empty")]
    [InlineData("noise")]
    public void ACopyThatIsNoCopy_IsWrittenAgain(string left)
    {
        CompressedRuntimeSet.Write(_served, _compressed);
        foreach (var copy in new[] { Copy("br/runtime.js"), Copy("gzip/runtime.js") })
        {
            var whole = File.ReadAllBytes(copy);
            File.WriteAllBytes(copy, left switch
            {
                "half" => whole[..(whole.Length / 2)],
                "empty" => [],
                _ => Encoding.UTF8.GetBytes("no compressed file at all, only words"),
            });
        }

        CompressedRuntimeSet.Write(_served, _compressed).Should().Be(2);

        Decoded("br/runtime.js").Should().Be(Core);
        Decoded("gzip/runtime.js").Should().Be(Core);
    }

    [Fact]
    public void ACopyOfAModuleTheSetNoLongerHolds_IsRemoved()
    {
        CompressedRuntimeSet.Write(_served, _compressed);
        File.Delete(Path.Combine(_served, "chunks", "shared-1.js"));

        CompressedRuntimeSet.Write(_served, _compressed);

        Files().Should().BeEquivalentTo("br/runtime.js", "gzip/runtime.js");
    }

    private string Copy(string file) => Path.Combine(_compressed, file.Replace('/', Path.DirectorySeparatorChar));

    private List<string> Files() => Directory.GetFiles(_compressed, "*", SearchOption.AllDirectories)
        .Select(file => Path.GetRelativePath(_compressed, file).Replace('\\', '/')).ToList();

    private string Decoded(string file)
    {
        using var copy = File.OpenRead(Copy(file));
        using Stream decoder = file.StartsWith("br/", StringComparison.Ordinal)
            ? new BrotliStream(copy, CompressionMode.Decompress)
            : new GZipStream(copy, CompressionMode.Decompress);
        using var text = new StreamReader(decoder, Encoding.UTF8);
        return text.ReadToEnd();
    }

    private static long AtItsBest(string text)
    {
        using var body = new MemoryStream();
        using (var encoder = new BrotliStream(body, CompressionLevel.SmallestSize, leaveOpen: true)) encoder.Write(Encoding.UTF8.GetBytes(text));
        return body.Length;
    }
}
