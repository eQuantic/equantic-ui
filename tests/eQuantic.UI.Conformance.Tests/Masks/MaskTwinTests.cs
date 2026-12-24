using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using eQuantic.UI.Conformance.Tests.Infrastructure;
using eQuantic.UI.Masking;
using eQuantic.UI.Primitives;
using FluentAssertions;
using Xunit;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The mask engine in the browser answers what .NET answers (#1973): its twin, in the bundle the Server serves, run by
/// the SDK's embedded Bun, is asked every case of the corpus measured from .NET's <c>MaskedTextProvider</c> and
/// winforms' composites, and replays the seeded sessions and the history the formatter answered on .NET, step by step.
/// The page culture is installed per case with the data the server writes for it, as boot installs it. The characters
/// at the Unicode classes' edges are the corpus's and the sessions' own: fullwidth and Arabic-Indic digits, a
/// combining mark, an accented letter and a letter outside the Basic Multilingual Plane, where JavaScript's tables are
/// not .NET's.
/// </summary>
public class MaskTwinTests
{
    /// <summary>What the twin answered for each case, measured as <see cref="MaskCorpusMeasurement"/> measures .NET.</summary>
    private const string CaseDriver = """
        const name = (hint) => hint === undefined ? 'Unknown' : hint[0].toUpperCase() + hint.slice(1);
        const install = (culture) => $installCulture(culture, culture, {}, culture === '' ? null : cultures[culture]);
        const text = (op, numbers) => { let at = op.indexOf(':'); for (let n = 0; n < numbers; n++) at = op.indexOf(':', at + 1); return op.slice(at + 1); };
        const number = (op, index) => parseInt(op.split(':')[index + 1], 10);
        const snapshot = (p) => ({
          display: p.toDisplayString(), toString: p.toString(), promptLiterals: p.toStringWith(true, true),
          literalsOnly: p.toStringWith(false, true), promptOnly: p.toStringWith(true, false), raw: p.toStringWith(false, false),
          ignorePassword: p.toStringRange(true, true, true, 0, p.length), password: p.toStringRange(false, true, true, 0, p.length),
          maskCompleted: p.maskCompleted, maskFull: p.maskFull, assigned: p.assignedEditPositionCount,
          available: p.availableEditPositionCount, lastAssigned: p.lastAssignedPosition,
        });
        const positions = (p) => {
          const o = { isEdit: [], editFwd: [], editBack: [], assignedFwd: [], assignedBack: [], unassignedFwd: [], unassignedBack: [] };
          for (let i = 0; i <= p.length; i++) {
            o.isEdit.push(p.isEditPosition(i));
            o.editFwd.push(p.findEditPositionFrom(i, true)); o.editBack.push(p.findEditPositionFrom(i, false));
            o.assignedFwd.push(p.findAssignedEditPositionFrom(i, true)); o.assignedBack.push(p.findAssignedEditPositionFrom(i, false));
            o.unassignedFwd.push(p.findUnassignedEditPositionFrom(i, true)); o.unassignedBack.push(p.findUnassignedEditPositionFrom(i, false));
          }
          return o;
        };
        const run = (p, op) => {
          const kind = op.split(':', 1)[0];
          const at = { v: 0 }, hint = { v: undefined };
          const ok =
            kind === 'add' ? p.add(text(op, 0)[0], at, hint) :
            kind === 'addS' ? p.addString(text(op, 0), at, hint) :
            kind === 'insertAt' ? p.insertAt(text(op, 1)[0], number(op, 0), at, hint) :
            kind === 'insertAtS' ? p.insertAt(text(op, 1), number(op, 0), at, hint) :
            kind === 'replace' ? p.replace(text(op, 1)[0], number(op, 0), at, hint) :
            kind === 'replaceR' ? p.replaceRange(text(op, 2)[0], number(op, 0), number(op, 1), at, hint) :
            kind === 'replaceS' ? p.replaceString(text(op, 1), number(op, 0), at, hint) :
            kind === 'replaceSR' ? p.replaceStringRange(text(op, 2), number(op, 0), number(op, 1), at, hint) :
            kind === 'removeAt' ? p.removeAt(number(op, 0), number(op, 0), at, hint) :
            kind === 'removeRange' ? p.removeAt(number(op, 0), number(op, 1), at, hint) :
            kind === 'remove' ? p.remove(at, hint) :
            kind === 'set' ? p.set(text(op, 0), at, hint) :
            (p.clear(hint), at.v = -2, true);
          return { op, ok, testPosition: at.v, hint: name(hint.v), state: snapshot(p) };
        };
        for (const c of providerCases) {
          install(c.culture);
          const json = { kind: 'provider', name: c.name, mask: c.mask, culture: c.culture, options: c.options };
          let p;
          try {
            const o = c.options;
            p = new MaskEngine(c.mask, o.AllowPromptAsInput ?? true, o.PromptChar ?? '_', o.PasswordChar ?? '\u0000', o.AsciiOnly ?? false);
            if (o.ResetOnPrompt !== undefined) p.resetOnPrompt = o.ResetOnPrompt;
            if (o.ResetOnSpace !== undefined) p.resetOnSpace = o.ResetOnSpace;
            if (o.SkipLiterals !== undefined) p.skipLiterals = o.SkipLiterals;
            if (o.IncludeLiterals !== undefined) p.includeLiterals = o.IncludeLiterals;
            if (o.IncludePrompt !== undefined) p.includePrompt = o.IncludePrompt;
          } catch (e) {
            json.construct = { exception: e.name, message: e.message };
            console.log('=' + JSON.stringify(json));
            continue;
          }
          json.initial = snapshot(p);
          json.positions = positions(p);
          json.steps = c.operations.map((op) => { try { return run(p, op); } catch (e) { return { op, exception: e.name }; } });
          json.positionsAfter = positions(p);
          console.log('=' + JSON.stringify(json));
        }
        for (const c of editingCases) {
          install(c.culture);
          const field = new MaskEditor(new MaskEngine(c.mask));
          const steps = c.steps.map((s) => {
            field.selectionStart = s.selectionStart;
            field.selectionLength = s.selectionLength;
            const before = field.engine.toStringWith(true, true);
            let rejected = null;
            const reject = (hint) => { rejected = rejected === null ? name(hint) : rejected + ',' + name(hint); };
            if (s.op === 'type') field.type(s.text[0], false, reject);
            else if (s.op === 'overtype') field.type(s.text[0], true, reject);
            else if (s.op === 'back') field.delete(false, reject);
            else if (s.op === 'delete') field.delete(true, reject);
            else if (s.op === 'paste') field.paste(s.text, reject);
            else field.setText(s.text, reject);
            return {
              op: s.op, selectionStart: s.selectionStart, selectionLength: s.selectionLength, text: s.text, before,
              after: field.engine.toStringWith(true, true), caret: field.selectionStart, rejected,
              maskCompleted: field.engine.maskCompleted, maskFull: field.engine.maskFull,
              raw: field.engine.toStringWith(false, false), literalsOnly: field.engine.toStringWith(false, true),
            };
          });
          console.log('=' + JSON.stringify({ kind: 'editing', name: c.name, mask: c.mask, culture: c.culture, steps }));
        }
        """;

    /// <summary>Each session replayed on the twin's <c>MaskFormatter</c>: the index of the first step whose answer differs
    /// from .NET's, with both, or -1.</summary>
    private const string SessionDriver = """
        const value = (v) => v === null ? null : new TextEditingValue(v.text, v.selectionBase, v.selectionExtent);
        const same = (a, b) => a === null || b === null ? a === b
          : a.text === b.text && a.selectionBase === b.selectionBase && a.selectionExtent === b.selectionExtent;
        const shown = (v) => v === null ? null : { text: v.text, selectionBase: v.selectionBase, selectionExtent: v.selectionExtent };
        for (const session of sessions) {
          $installCulture(session.culture, session.culture, {}, session.culture === '' ? null : cultures[session.culture]);
          const formatter = new MaskFormatter(session.mask);
          let differs = -1, got = null;
          for (let i = 0; i < session.steps.length; i++) {
            const step = session.steps[i];
            const current = value(step.current);
            const answer = step.edit !== null
              ? formatter.format(current, new TextEdit(step.edit.start, step.edit.end, step.edit.text, step.edit.kind))
              : formatter.command(current, step.command);
            if (!same(answer ?? null, value(step.answer))) { differs = i; got = shown(answer ?? null); break; }
          }
          console.log('=' + JSON.stringify({ name: session.name, differs, got }));
        }
        """;

    private static readonly JsonSerializerOptions Camel = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static string Program(string driver, string inputs, IEnumerable<string> cultures)
    {
        var runtime = ConformanceRunner.RuntimeJsUrl() ?? throw new InvalidOperationException("No served runtime.js.");
        var data = new JsonObject();
        foreach (var culture in cultures.Distinct().Where(culture => culture.Length > 0))
            data[culture] = JsonNode.Parse(eQuantic.UI.Web.CultureFormatBridge.SerializeJson(CultureInfo.GetCultureInfo(culture)));
        return $$"""
            import { MaskEngine, MaskEditor, MaskFormatter, TextEdit, TextEditingValue, installCulture as $installCulture } from '{{runtime}}';
            const cultures = {{data.ToJsonString()}};
            {{inputs}}
            {{driver}}
            """;
    }

    private static List<JsonNode> Answers(string program) =>
        JsExecutor.Run(program, timeoutMs: 600_000).Split('\n')
            .Where(line => line.StartsWith('='))
            .Select(line => JsonNode.Parse(line.TrimEnd('\r')[1..])!)
            .ToList();

    [SkippableFact]
    public void EveryCorpusCase_AnswersInTheBrowserAsDotNet()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var provider = new JsonArray(MaskCorpusCases.Provider.Select(c => (JsonNode)new JsonObject
        {
            ["name"] = c.Name, ["mask"] = c.Mask, ["culture"] = c.Culture, ["options"] = c.Options.ToJson(),
            ["operations"] = new JsonArray(c.Operations.Select(op => (JsonNode)JsonValue.Create(op)!).ToArray()),
        }).ToArray());
        var editing = new JsonArray(MaskCorpusCases.Editing.Select(c => (JsonNode)new JsonObject
        {
            ["name"] = c.Name, ["mask"] = c.Mask, ["culture"] = c.Culture,
            ["steps"] = new JsonArray(c.Steps.Select(s => (JsonNode)new JsonObject
            {
                ["op"] = s.Operation, ["selectionStart"] = s.SelectionStart, ["selectionLength"] = s.SelectionLength, ["text"] = s.Text,
            }).ToArray()),
        }).ToArray());
        var inputs = $"const providerCases = {provider.ToJsonString()};\nconst editingCases = {editing.ToJsonString()};";
        var cultures = MaskCorpusCases.Provider.Select(c => c.Culture).Concat(MaskCorpusCases.Editing.Select(c => c.Culture));

        var answers = Answers(Program(CaseDriver, inputs, cultures));

        var pinned = MaskCorpusFile.Pinned().Read()["cases"]!.AsArray();
        answers.Should().HaveCount(pinned.Count, "the twin answers every case of the corpus");
        for (var i = 0; i < pinned.Count; i++)
        {
            if (JsonNode.DeepEquals(answers[i], pinned[i])) continue;
            answers[i].ToJsonString().Should().Be(pinned[i]!.ToJsonString(),
                $"case '{pinned[i]!["name"]}' answers in the browser what .NET answers");
        }
    }

    /// <summary>The seeded sessions of every corpus mask, and the history's scenarios, replayed on the twin.</summary>
    [SkippableFact]
    public void TheSessionsAndTheHistory_AnswerInTheBrowserAsOnDotNet()
    {
        Skip.IfNot(JsExecutor.EngineName == "bun", "The twin runs in the embedded Bun, and the engine here is not Bun.");
        var sessions = MaskSession.CorpusMasks()
            .Select(m => (Name: $"{m.Mask} in '{m.Culture}'", m.Mask, m.Culture,
                Steps: new MaskSession(m.Mask, m.Culture, MaskSession.SeedOf(m.Mask, m.Culture)).Run(2000)))
            .Append((Name: "undo a paste", Mask: "000.000.000-00", Culture: "pt-BR", Steps: UndoAPaste()))
            .Append((Name: "a reset is not undone", Mask: "000.000.000-00", Culture: "pt-BR", Steps: AResetIsNotUndone()))
            .ToList();
        var json = new JsonArray(sessions.Select(s => (JsonNode)new JsonObject
        {
            ["name"] = s.Name, ["mask"] = s.Mask, ["culture"] = s.Culture,
            ["steps"] = new JsonArray(s.Steps.Select(Step).ToArray()),
        }).ToArray());

        var answers = Answers(Program(SessionDriver, $"const sessions = {json.ToJsonString()};", sessions.Select(s => s.Culture)));

        answers.Should().HaveCount(sessions.Count, "the twin replays every session");
        for (var i = 0; i < sessions.Count; i++)
        {
            var differs = answers[i]["differs"]!.GetValue<int>();
            if (differs < 0) continue;
            var step = sessions[i].Steps[differs];
            $"{answers[i]["got"]?.ToJsonString()}".Should().Be(
                $"{(step.Answer is { } a ? Value(a).ToJsonString() : "")}",
                $"step {differs} of {sessions[i].Name}, {(object?)step.Edit ?? step.Command} on {step.Current}, answers in the browser as on .NET");
        }
    }

    private static JsonObject Value(TextEditingValue value) => new()
    {
        ["text"] = value.Text, ["selectionBase"] = value.SelectionBase, ["selectionExtent"] = value.SelectionExtent,
    };

    private static JsonNode Step(MaskSessionStep step) => new JsonObject
    {
        ["current"] = Value(step.Current),
        ["edit"] = step.Edit is { } edit
            ? new JsonObject
            {
                ["start"] = edit.Start, ["end"] = edit.End, ["text"] = edit.Text,
                ["kind"] = JsonNamingPolicy.CamelCase.ConvertName(edit.Kind.ToString()),
            }
            : null,
        ["command"] = step.Command is { } command ? JsonNamingPolicy.CamelCase.ConvertName(command.ToString()) : null,
        ["answer"] = step.Answer is { } answer ? Value(answer) : null,
    };

    /// <summary>The spec's "Undo a paste", recorded on .NET: three digits typed, a paste after them, two undos, a third
    /// that finds nothing and a redo.</summary>
    private static List<MaskSessionStep> UndoAPaste() => Recorded(formatter =>
    {
        var steps = new List<MaskSessionStep>();
        var value = new TextEditingValue("", 0, 0);
        foreach (var ch in "123") value = Edit(formatter, steps, value, new TextEdit(value.SelectionStart, value.SelectionEnd, ch.ToString(), TextEditKind.Typed));
        value = Edit(formatter, steps, value, new TextEdit(3, 3, "45678901", TextEditKind.Pasted));
        for (var i = 0; i < 3; i++) value = Command(formatter, steps, value, TextCommand.Undo);
        Command(formatter, steps, value, TextCommand.Redo);
        return steps;
    });

    /// <summary>The spec's "A value from outside is not undone", recorded on .NET.</summary>
    private static List<MaskSessionStep> AResetIsNotUndone() => Recorded(formatter =>
    {
        var steps = new List<MaskSessionStep>();
        var value = new TextEditingValue("", 0, 0);
        foreach (var ch in "123") value = Edit(formatter, steps, value, new TextEdit(value.SelectionStart, value.SelectionEnd, ch.ToString(), TextEditKind.Typed));
        var reset = Edit(formatter, steps, new TextEditingValue("", 0, 0), new TextEdit(0, 0, "4", TextEditKind.Typed));
        var back = Command(formatter, steps, reset, TextCommand.Undo);
        Command(formatter, steps, back, TextCommand.Undo);
        return steps;
    });

    private static List<MaskSessionStep> Recorded(Func<MaskFormatter, List<MaskSessionStep>> record)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        try
        {
            return record(new MaskFormatter("000.000.000-00"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static TextEditingValue Edit(MaskFormatter formatter, List<MaskSessionStep> steps, TextEditingValue current, TextEdit edit)
    {
        var answer = formatter.Format(current, edit);
        steps.Add(new MaskSessionStep(current, edit, null, answer));
        return answer;
    }

    private static TextEditingValue Command(MaskFormatter formatter, List<MaskSessionStep> steps, TextEditingValue current, TextCommand command)
    {
        var answer = formatter.Command(current, command);
        steps.Add(new MaskSessionStep(current, null, command, answer));
        return answer ?? current;
    }
}
