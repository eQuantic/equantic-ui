using eQuantic.Studio;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// What the desktop sample's "Copy C#" puts on the clipboard compiles where it is pasted (#2143). The sample writes that
/// C# as TEXT, which no build reads, so a button's knobs moved from an initializer to arguments and the copied code still
/// set <c>Loading</c> and <c>Disabled</c> in braces, which the compiler refuses.
/// </summary>
public class StudioCopiedCodeTests
{
    private const float Width = 1180;

    /// <summary>Taller than a window, so the inspector's switches are all in view and none needs a scroll first.</summary>
    private const float Height = 1800;

    private sealed class Clipboard : ITextClipboard
    {
        public string? Content { get; private set; }

        public Task<string?> ReadAsync() => Task.FromResult(Content);

        public void Write(string text) => Content = text;
    }

    private static IEnumerable<LayoutNode> Walk(LayoutNode node)
    {
        yield return node;
        foreach (var child in node.Children)
            foreach (var below in Walk(child))
                yield return below;
    }

    private static void Press(PhotonHost host, LayoutNode node)
    {
        var at = node.Bounds.Center;
        host.PressDown(at.X, at.Y);
        host.PressUp(at.X, at.Y);
        host.RenderFrame(new DisplayListBuilder(), 0);
    }

    /// <summary>The control beside its name, as the inspector draws each state: a row of the two.</summary>
    private static LayoutNode SwitchOf(PhotonHost host, string state) =>
        Walk(host.LastFrame!.Root).Single(n =>
            n.Children is [_, { Source: Text name }] && name.Content == state).Children[0];

    private static string Copy(params string[] states)
    {
        var clipboard = new Clipboard();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["section"] = GallerySection.Buttons.ToString() })
            .Build();
        var host = new PhotonHost(new StudioShell(configuration, clipboard: clipboard), PhotonTheme.Instance,
            TestSettings.Light, Width, Height);
        host.RenderFrame(new DisplayListBuilder(), 0);

        foreach (var state in states) Press(host, SwitchOf(host, state));
        Press(host, Walk(host.LastFrame!.Root).Single(n => n.Source is Text { Content: "Copy C#" }));

        clipboard.Content.Should().NotBeNull("the button writes the specimen's C#");
        return clipboard.Content!;
    }

    [Theory]
    [InlineData]
    [InlineData("Loading")]
    [InlineData("Disabled")]
    [InlineData("Loading", "Disabled")]
    public void WhatCopyWrites_CompilesWhereItIsPasted(params string[] states)
    {
        var copied = Copy(states);

        foreach (var state in new[] { "Loading", "Disabled" })
            copied.Contains($"{state}: true", StringComparison.OrdinalIgnoreCase).Should().Be(states.Contains(state),
                $"the specimen is {(states.Contains(state) ? "" : "not ")}{state} and the copied code builds it: {copied}");

        var pasted = CSharpSyntaxTree.ParseText($$"""
            using eQuantic.UI.Components;
            using eQuantic.UI.Primitives;

            static class Pasted
            {
                static readonly Button Specimen = {{copied}}
            }
            """);
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Append(typeof(VisualNode).Assembly.Location)
            .Append(typeof(eQuantic.UI.Components.Button).Assembly.Location)
            .Distinct(StringComparer.Ordinal)
            .Select(path => TestReferences.Of(path));

        CSharpCompilation.Create("Pasted", [pasted], references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .Should().BeEmpty($"this is what a developer pastes: {copied}");
    }
}
