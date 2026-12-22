using System.Text;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// An app's own key bindings over the code engine's defaults (#1010) answer the same keys the same way on both
/// sides: the C# engine, and its twin in the bundle the Server serves, run by the SDK's embedded Bun. Which
/// defaults an app's bindings leave out is decided by the engine's keymap (<c>CodeKeymap.Bindings</c>), written
/// in C# 15 with a labeled <c>continue</c> where a flag did it (#2018), so the twin is where the jump is proved
/// to mean in JavaScript what it means in .NET.
/// <para>
/// Compared over seeded sessions: an editor over a real source file, a few bindings of the app's drawn from a
/// palette that names a default's chord, a chord no default has, a key a default chord of two keys starts on,
/// and a chord of two keys of the app's own, then keys pressed, read after every one: whether it was claimed,
/// every selection, the line count and a hash of the whole text.
/// </para>
/// </summary>
public class CodeKeymapTwinTests
{
    /// <summary>One binding of the app's: its chord, the command as C# names it, and the first half of a
    /// chord of two keys, when it is one.</summary>
    private sealed record Binding(string Key, int Modifiers, string Command, string? FirstKey = null, int FirstModifiers = 0);

    /// <summary>A key pressed.</summary>
    private sealed record Press(string Key, int Modifiers);

    private sealed record Session(bool Apple, CodePosition Caret, List<int> Bindings, List<Press> Presses);

    private const int Shift = (int)KeyModifiers.Shift;
    private const int Alt = (int)KeyModifiers.Alt;
    private const int Command = (int)KeyModifiers.Command;

    /// <summary>What an app binds: a default's chord taken for another command, one given back to the host, a
    /// chord no default has, a key the defaults' chords of two keys start on, and a chord of two keys of its own,
    /// one of them starting where the defaults' do.</summary>
    private static readonly Binding[] Palette =
    [
        new("a", Command, nameof(CodeCommand.CursorDocumentEnd)),
        new("d", Command, nameof(CodeCommand.SelectAll)),
        new("z", Command, nameof(CodeCommand.None)),
        new("ArrowLeft", 0, nameof(CodeCommand.CursorDocumentStart)),
        new("k", Command, nameof(CodeCommand.None)),
        new("x", Command, nameof(CodeCommand.SelectAll), "k", Command),
        new("e", Command, nameof(CodeCommand.CursorLineEnd), "j", Command),
        new("End", Shift, nameof(CodeCommand.None)),
    ];

    /// <summary>The keys pressed: the palette's, the defaults' around them, and the halves of chords.</summary>
    private static readonly Press[] Keys =
    [
        new("a", Command), new("d", Command), new("z", Command), new("z", Shift | Command), new("ArrowLeft", 0),
        new("ArrowLeft", Shift), new("ArrowRight", 0), new("ArrowRight", Alt), new("ArrowDown", 0), new("k", Command),
        new("i", Command), new("x", Command), new("j", Command), new("e", Command), new("0", Command),
        new("End", Shift), new("End", 0), new("Home", 0), new("Backspace", 0), new("Escape", 0),
    ];

    private static uint Hash(string text)
    {
        var hash = 2166136261u;
        foreach (var c in text) hash = (hash ^ c) * 16777619u;
        return hash;
    }

    private static string State(CodeEditorController editor, bool claimed)
    {
        var selections = string.Join(",", editor.Selections.Select(selection =>
            $"{selection.Anchor.Line}:{selection.Anchor.Column}>{selection.Focus.Line}:{selection.Focus.Column}"));
        return $"{(claimed ? 1 : 0)}|{selections}|{editor.Document.LineCount}|{Hash(editor.Document.Text)}";
    }

    private static List<string> RunOnDotNet(string text, Session session)
    {
        var editor = new CodeEditorController(text, CodeLanguages.CSharp);
        // The fold regions are an answer that arrives later, after a pause in typing, on a timer here and on a
        // later turn on the web: ⌘K waits for a fold chord's second half only once they are in. They are the folding
        // twin's to compare; here they are off on both sides, so a key is compared with the keymap's answer alone.
        editor.Folding.Enabled = false;
        foreach (var index in session.Bindings)
        {
            var binding = Palette[index];
            editor.KeyBindings.Add(new CodeKeyBinding(new KeyChord(binding.Key, (KeyModifiers)binding.Modifiers),
                Enum.Parse<CodeCommand>(binding.Command))
            {
                First = binding.FirstKey is { } first ? new KeyChord(first, (KeyModifiers)binding.FirstModifiers) : null,
            });
        }
        editor.Selection = new CodeRange(session.Caret);
        var convention = session.Apple ? KeyboardConvention.Apple : KeyboardConvention.Standard;
        return session.Presses
            .Select(press => State(editor, editor.HandleKey(press.Key, (KeyModifiers)press.Modifiers, convention, null)))
            .ToList();
    }

    /// <summary>Seeded sessions over <paramref name="text"/>: from a random place, one to four of the palette's
    /// bindings, then keys.</summary>
    private static List<Session> Sessions(string text, int count, int seed)
    {
        var random = new Random(seed);
        var document = CodeDocument.FromText(text);
        var sessions = new List<Session>();
        for (var s = 0; s < count; s++)
        {
            var line = random.Next(1, document.LineCount - 1);
            var caret = new CodePosition(line, random.Next(document.Line(line).Length + 1));
            var bindings = Enumerable.Range(0, Palette.Length).OrderBy(_ => random.Next()).Take(random.Next(1, 5)).ToList();
            var presses = Enumerable.Range(0, random.Next(6, 16)).Select(_ => Keys[random.Next(Keys.Length)]).ToList();
            sessions.Add(new Session(random.Next(2) == 0, caret, bindings, presses));
        }
        return sessions;
    }

    /// <summary>The command's name on the twin's side, where an enum is its member's name in camel case.</summary>
    private static string TwinName(string command) => char.ToLowerInvariant(command[0]) + command[1..];

    private static string SessionProgram(string runtime, string text, IReadOnlyList<Session> sessions)
    {
        var palette = JsonSerializer.Serialize(Palette.Select(binding => new object?[]
            { binding.Key, binding.Modifiers, TwinName(binding.Command), binding.FirstKey, binding.FirstModifiers }));
        var encoded = JsonSerializer.Serialize(sessions.Select(session => new
        {
            apple = session.Apple,
            line = session.Caret.Line,
            column = session.Caret.Column,
            bindings = session.Bindings,
            presses = session.Presses.Select(press => new object[] { press.Key, press.Modifiers }),
        }));
        return $$"""
            import { CodeEditorController, CodeLanguages, CodeRange, CodePosition, CodeKeyBinding, KeyChord } from '{{runtime}}';
            const text = {{JsonSerializer.Serialize(text)}};
            const palette = {{palette}};
            const sessions = {{encoded}};
            const settle = () => new Promise((resolve) => setTimeout(resolve, 0));
            const hash = (text) => {
              let hash = 2166136261;
              for (let i = 0; i < text.length; i++) hash = Math.imul(hash ^ text.charCodeAt(i), 16777619) >>> 0;
              return hash;
            };
            const state = (editor, claimed) => {
              const selections = editor.selections.map((selection) =>
                `${selection.anchor.line}:${selection.anchor.column}>${selection.focus.line}:${selection.focus.column}`).join(',');
              return `${claimed ? 1 : 0}|${selections}|${editor.document.lineCount}|${hash(editor.document.text)}`;
            };
            for (const session of sessions) {
              const editor = new CodeEditorController(text, CodeLanguages.cSharp);
              editor.folding.enabled = false;
              for (const index of session.bindings) {
                const [key, modifiers, command, firstKey, firstModifiers] = palette[index];
                const binding = new CodeKeyBinding(new KeyChord(key, modifiers), command);
                binding.first = firstKey == null ? null : new KeyChord(firstKey, firstModifiers);
                editor.keyBindings.push(binding);
              }
              editor.selection = new CodeRange(new CodePosition(session.line, session.column));
              const convention = session.apple ? 'apple' : 'standard';
              const states = [];
              for (const [key, modifiers] of session.presses) {
                const claimed = editor.handleKey(key, modifiers, convention, null);
                await settle();
                states.push(state(editor, claimed));
              }
              console.log('=' + JSON.stringify(states));
            }
            """;
    }

    [SkippableFact]
    public void AnAppsBindings_OverTheDefaults_AnswerEveryKeyAlikeOnBothSides()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find()!, "src", "eQuantic.UI.Code", "Editing", "CodeKeymap.cs"))
            .Replace("\r\n", "\n");
        var sessions = Sessions(text, 120, 2026_11_29);

        var web = JsExecutor.Run(SessionProgram(runtime, text, sessions), timeoutMs: 300_000)
            .Split('\n').Where(line => line.StartsWith('=')).ToList();

        var differences = new StringBuilder();
        var count = 0;
        var steps = 0;
        var claimed = 0;
        var givenBack = 0;
        for (var i = 0; i < sessions.Count; i++)
        {
            var dotnet = RunOnDotNet(text, sessions[i]);
            steps += dotnet.Count;
            claimed += dotnet.Count(state => state[0] == '1');
            givenBack += dotnet.Count(state => state[0] == '0');
            var twin = i < web.Count ? JsonSerializer.Deserialize<List<string>>(web[i].TrimEnd('\r')[1..])! : [];
            var at = Enumerable.Range(0, dotnet.Count).FirstOrDefault(step => step >= twin.Count || dotnet[step] != twin[step], -1);
            if (at < 0) continue;
            if (count++ < 3)
            {
                var bound = string.Join(" ", sessions[i].Bindings.Select(index => Palette[index]));
                var keys = string.Join(" ", sessions[i].Presses.Take(at + 1).Select(press => $"[{press.Key}+{press.Modifiers}]"));
                differences.Append($"\n  session {i} ({(sessions[i].Apple ? "apple" : "standard")}), bound {bound}, step {at} after {keys}:"
                    + $"\n    .NET    {dotnet[at]}\n    the web {(at < twin.Count ? twin[at] : "(none)")}");
            }
        }

        web.Should().HaveCount(sessions.Count, "every session reached its end on the web");
        steps.Should().BeGreaterThan(1000, "the keys are what is compared");
        claimed.Should().BeGreaterThan(300, "most keys are the editor's");
        givenBack.Should().BeGreaterThan(100, "and a key the app gives back is the host's often enough to compare");
        count.Should().Be(0, $"an app's bindings answer the keys the same on both sides:{differences}");
    }
}
