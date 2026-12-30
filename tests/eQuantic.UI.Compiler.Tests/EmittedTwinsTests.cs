using eQuantic.UI.Compiler;
using eQuantic.UI.Compiler.Services;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Compiler.Tests;

/// <summary>
/// A twin's file is named for its TYPE and nothing else, so two types of one name are one file and
/// the second replaces the first. C# is happy — the namespaces separate them — and the failure
/// arrives in the browser as a component dying on a field its class does not have. Reported by the
/// site, which met it with two `record BenchSeat` in different namespaces and spent the debugging
/// on a runtime error whose cause was a build that had quietly dropped a file.
/// </summary>
public class EmittedTwinsTests
{
    private static string Here(string path) => path;

    [Fact]
    public void TwoTypesOfOneName_InDifferentFiles_AreRefused()
    {
        var twins = new EmittedTwins();
        twins.Claim("BenchSeat", "App.Sections.BenchSeat", "Sections/Bench.cs", Here, out _).Should().Be(TwinClaim.Fresh);

        twins.Claim("BenchSeat", "App.Pages.BenchSeat", "Pages/Bench.cs", Here, out var collision).Should().Be(TwinClaim.Collision);

        collision.Should().NotBeNull();
        collision.Should().Contain("BenchSeat").And.Contain("Sections/Bench.cs");
        collision.Should().Contain("named for its TYPE", "the message has to say WHY namespaces do not help");
    }

    [Fact]
    public void TwoTypesOfOneName_InTheSameFile_AreRefusedToo()
    {
        var twins = new EmittedTwins();
        twins.Claim("Seat", "App.Sections.Seat", "Bench.cs", Here, out _).Should().Be(TwinClaim.Fresh);

        twins.Claim("Seat", "App.Pages.Seat", "Bench.cs", Here, out var same)
            .Should().Be(TwinClaim.Collision);
        same.Should().Contain("another type of the same name in this file");
    }

    [Fact]
    public void TheSameTwinEmittedTwice_IsNotACollision()
    {
        var twins = new EmittedTwins();
        twins.Claim("Seat", "App.Seat", "Bench.cs", Here, out _).Should().Be(TwinClaim.Fresh);
        // REPEAT, not Fresh: the writer must skip it. Its source map embeds the C# path, so writing it
        // again would map the module to another file.
        twins.Claim("Seat", "App.Seat", "Bench.cs", Here, out _).Should().Be(TwinClaim.Repeat);
        twins.Claim("Seat", "App.Seat", "Other.cs", Here, out _).Should().Be(TwinClaim.Repeat);
    }

    /// <summary>`Seat` and `seat` are two types to C# and ONE file to Windows and to macOS as it
    /// ships. Keying by ordinal would let the second overwrite the first on the machines most
    /// people build on and pass on Linux, which is worse than either — a source tree has to build
    /// the same everywhere.</summary>
    [Fact]
    public void NamesDifferingOnlyInCase_AreRefused_BecauseAFilenameDoesNotCare()
    {
        var twins = new EmittedTwins();
        twins.Claim("Seat", "App.Seat", "a.cs", Here, out _).Should().Be(TwinClaim.Fresh);

        twins.Claim("seat", "App.seat", "b.cs", Here, out var collision).Should().Be(TwinClaim.Collision);

        collision.Should().NotBeNull();
        collision.Should().Contain("differ only in case",
            "the message must say WHY two different names collide, or it reads as a compiler bug");
        collision.Should().Contain("'seat'").And.Contain("'Seat'");
    }

    [Fact]
    public void DifferentNames_NeverCollide()
    {
        var twins = new EmittedTwins();
        twins.Claim("Seat", "App.Seat", "a.cs", Here, out _).Should().Be(TwinClaim.Fresh);
        twins.Claim("Bench", "App.Bench", "b.cs", Here, out _).Should().Be(TwinClaim.Fresh);
    }

    /// <summary>The shape the site actually hit: two records of one name, different members. The
    /// compiler emits both — it is the FILE they land in that is shared.</summary>
    [Fact]
    public void TheCompilerEmitsBothTypes_WhichIsWhyTheWriterHasToRefuse()
    {
        const string source = """
            namespace App.Sections { public sealed record BenchSeat(string Label, int Row, string Tone); }
            namespace App.Pages { public sealed record BenchSeat(string Name, bool Taken); }
            """;
        var results = new ComponentCompiler().CompileSource(source, "Bench.cs").ToList();

        results.Should().HaveCount(2);
        results.Select(r => r.ComponentName).Should().AllBe("BenchSeat");
        results[0].TypeScript.Should().NotBe(results[1].TypeScript,
            "they are different types — which is exactly what makes one file wrong");
    }

    /// <summary>
    /// `obj/Debug/…/AppUI.g.cs` and `obj/Release/…/AppUI.g.cs`
    /// collected together, which is one generated type written twice by two configurations. This
    /// one hits CI every time, because CI builds Release over a tree that has a Debug obj.
    /// </summary>
    [Fact]
    public void OneGeneratedTypeFromTwoConfigurations_IsNotACollision()
    {
        var twins = new EmittedTwins();
        twins.Claim("AppUI", "App.AppUI", "obj/Debug/net10.0/generated/AppUI.g.cs", Here, out _)
            .Should().Be(TwinClaim.Fresh);

        twins.Claim("AppUI", "App.AppUI", "obj/Release/net10.0/generated/AppUI.g.cs", Here, out var message)
            .Should().Be(TwinClaim.Repeat);
        message.Should().BeNull("one type written twice is not worth a word to anybody");
    }

    /// <summary>
    /// The guard on the guard: one type arriving twice must not make the ORIGINAL bug pass. What
    /// separates them is not the namespace — grouping the FILE by namespace would let two
    /// `BenchSeat` through, which is the bug this class exists for — it is whether the two claims
    /// are the same TYPE. Same name, different identity: still refused.
    /// </summary>
    [Fact]
    public void TwoTypesOfOneName_AreStillRefused_NowThatOneTypeMayRepeat()
    {
        var twins = new EmittedTwins();
        twins.Claim("BenchSeat", "App.Sections.BenchSeat", "a.cs", Here, out _)
            .Should().Be(TwinClaim.Fresh);

        twins.Claim("BenchSeat", "App.Pages.BenchSeat", "b.cs", Here, out var error)
            .Should().Be(TwinClaim.Collision);
        error.Should().Contain("named for its TYPE");
    }
}
