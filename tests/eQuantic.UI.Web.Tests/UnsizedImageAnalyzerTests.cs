using System.Collections.Immutable;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace eQuantic.UI.Web.Tests;

/// <summary>
/// An image built from a constant address that leaves a size out and declares no aspect is a build error (EQ3109, #682): a
/// string states no size, so the image could only throw where it is built.
/// </summary>
public class UnsizedImageAnalyzerTests
{
    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string body, string members = "")
    {
        var tree = CSharpSyntaxTree.ParseText($$"""
            using eQuantic.UI.Primitives;
            using static eQuantic.UI.Components.UI;

            public static class Probe
            {
                private static readonly ImageSource Hero = new("/images/hero.jpg", 1600, 900);
                {{members}}
                public static VisualNode Of(string url, SizeValue size, float ratio) => {{body}};
            }
            """, path: "Probe.cs");
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Select(path => (MetadataReference)TestReferences.Of(path))
            .Append(TestReferences.Of(typeof(Primitives.VisualNode).Assembly.Location))
            .Append(TestReferences.Of(typeof(Components.UI).Assembly.Location));
        var compilation = CSharpCompilation.Create("App", [tree], references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty("the probe is C# that compiles; only the analyzer may refuse it");
        return await compilation.WithAnalyzers([new UnsizedImageAnalyzer()]).GetAnalyzerDiagnosticsAsync();
    }

    [Theory]
    [InlineData("Image(\"/images/hero.jpg\", SizeValue.Fill)", "height", "an aspectRatio, the height")]
    [InlineData("new Image(\"/images/hero.jpg\", height: 200)", "width", "an aspectRatio, the width")]
    [InlineData("new Image(\"/images/hero.jpg\")", "width and height", "one size and an aspectRatio, both sizes")]
    [InlineData("Image(\"/images/hero.jpg\", 320, SizeValue.Hug)", "height", "an aspectRatio, the height")]
    [InlineData("Image(\"/images/hero.jpg\", width: default, height: 200)", "width", "an aspectRatio, the width")]
    [InlineData("Image(\"/images/hero.jpg\", SizeValue.Fill, aspectRatio: 0)", "height", "an aspectRatio, the height")]
    [InlineData("Image(label: \"Team\", width: SizeValue.Fill, source: \"/images/hero.jpg\")", "height", "an aspectRatio, the height")]
    [InlineData("Image(\"/images/hero.jpg\", aspectRatio: 1.5f)", "width and height", "one size and an aspectRatio, both sizes")]
    [InlineData("new Image(\"/images/hero.jpg\", aspectRatio: ratio)", "width and height", "one size and an aspectRatio, both sizes")]
    public async Task AConstantAddressWithASizeLeftOut_IsABuildError(string construction, string left, string write)
    {
        var error = (await AnalyzeAsync(construction)).Should().ContainSingle().Which;

        error.Id.Should().Be("EQ3109");
        error.Severity.Should().Be(DiagnosticSeverity.Error);
        error.GetMessage().Should().Be($"\"/images/hero.jpg\" states no size, and this image leaves its {left} out: write "
            + $"{write}, or a source that states its size (a member of Images, or new ImageSource(location, width, height))");
        error.Location.GetLineSpan().Path.Should().Be("Probe.cs");
    }

    [Fact]
    public async Task AConstantDeclaredElsewhere_IsSeen()
    {
        var diagnostics = await AnalyzeAsync("Image(Address, SizeValue.Fill)",
            "private const string Address = \"/images/hero.jpg\";");

        diagnostics.Should().ContainSingle().Which.GetMessage().Should().StartWith("\"/images/hero.jpg\" states no size");
    }

    [Theory]
    [InlineData("Image(\"/images/hero.jpg\", 640, 360)")]
    [InlineData("new Image(\"/images/hero.jpg\", 640, 360, ImageFit.Contain, \"Team\")")]
    [InlineData("Image(\"/images/hero.jpg\", SizeValue.Fill, SizeValue.Fill)")]
    [InlineData("Image(\"/images/hero.jpg\", SizeValue.Fill, aspectRatio: 16f / 9)")]
    [InlineData("Image(\"/images/hero.jpg\", SizeValue.Fill, aspectRatio: ratio)")]
    [InlineData("Image(\"/images/hero.jpg\", size, 200)")]
    [InlineData("Image(Hero, SizeValue.Fill)")]
    [InlineData("Image(url, SizeValue.Fill)")]
    [InlineData("Image(new ImageSource(\"/images/hero.jpg\", 1600, 900), SizeValue.Fill)")]
    [InlineData("Image(new ImageSource(\"/images/hero.jpg\"), SizeValue.Fill)")]
    [InlineData("new eQuantic.UI.Components.Avatar(\"Ana Lima\", imageSource: \"/images/hero.jpg\")")]
    public async Task WhatStatesASize_OrOnlyTheRunKnows_IsLeftAlone(string construction)
    {
        (await AnalyzeAsync(construction)).Should().BeEmpty();
    }

    /// <summary>A method that answers an image and takes less than the constructor is no factory of it: what it does with
    /// its string is its own.</summary>
    [Fact]
    public async Task AMethodThatDoesNotMirrorTheConstructor_IsNotReadAsOne()
    {
        var diagnostics = await AnalyzeAsync("Picture(\"/images/hero.jpg\")",
            "private static Image Picture(ImageSource source) => new(source, 320, 200);");

        diagnostics.Should().BeEmpty();
    }
}
