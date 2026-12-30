using System.Runtime.CompilerServices;
using System.Text.Json;
using eQuantic.Console;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Engine;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// The same keys on the same field of several lines leave the same text on Photon and in a browser (#2925): Enter wrote a line
/// on the web and submitted on Photon, and the arrows and Home and End had no lines to read.
/// <para>
/// The field is the dashboard's own <see cref="FieldLinesScreen"/>, compiled in, and what each sequence leaves is written ONCE,
/// in <c>tests/e2e/fixtures/field-keys.json</c>, which the browser types on the same page in
/// <c>tests/e2e/tests/field-lines.spec.ts</c>.
/// </para>
/// </summary>
public class TheSameKeysWriteTheSameTextTests
{
    private static readonly JsonElement Table = Load();

    private static JsonElement Load([CallerFilePath] string sourcePath = "")
    {
        var path = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(sourcePath)!, "..", "e2e", "fixtures", "field-keys.json"));
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.GetProperty("cases").Clone();
    }

    public static TheoryData<string> Cases() => [.. Table.EnumerateObject().Select(entry => entry.Name)];

    private sealed class Clipboard : ITextClipboard
    {
        private string? _text;

        public Task<string?> ReadAsync() => Task.FromResult(_text);

        public void Write(string text) => _text = text;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void TheKeys_LeaveWhatTheTableSays(string name)
    {
        var expected = Table.GetProperty(name);
        var host = new PhotonHost(new FieldLinesScreen(), PhotonTheme.Instance, TestSettings.Light, 900, 1400)
        {
            SmoothScroll = false,
            Clipboard = new Clipboard(),
        };
        host.RenderFrame(new DisplayListBuilder());
        host.RenderFrame(new DisplayListBuilder(), 16);
        var field = Comment(host).Bounds.Center;
        host.PressDown(field.X, field.Y);
        host.PressUp(field.X, field.Y);

        var now = 16;
        foreach (var key in expected.GetProperty("keys").EnumerateArray().Select(key => key.GetString()!))
        {
            Press(host, key);
            host.RenderFrame(new DisplayListBuilder(), now += 16);
        }

        Comment(host).Entry.Value.Should().Be(expected.GetProperty("value").GetString());
        host.Semantics().Should().Contain(node => node.Label == FieldLinesScreen.SentTimes(expected.GetProperty("sent").GetInt32()));
    }

    private static TextRegion Comment(PhotonHost host) =>
        host.LastFrame!.TextRegions.Single(region => region.Entry.Label == FieldLinesScreen.Comment);

    private static void Press(PhotonHost host, string key)
    {
        if (!key.StartsWith('['))
        {
            foreach (var character in key) host.TextInput(character.ToString()).Should().BeTrue();
            return;
        }
        var parts = key.Trim('[', ']').Split('+');
        var modifiers = parts[..^1].Aggregate(KeyModifiers.None, (held, part) => held | Enum.Parse<KeyModifiers>(part));
        host.KeyDown(parts[^1], modifiers).Should().BeTrue("the field takes {0}", key);
    }
}
