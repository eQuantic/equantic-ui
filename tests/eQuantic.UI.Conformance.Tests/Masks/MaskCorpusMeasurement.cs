using System.Globalization;
using System.Text.Json.Nodes;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// Asks every case of <see cref="MaskCorpusCases"/> of whatever answers a mask, and writes what it answered as the
/// corpus writes it. Measured from the real <see cref="System.ComponentModel.MaskedTextProvider"/>, it IS the corpus;
/// measured from the SDK's engine, it is compared case by case with the pinned one. Each case runs with the thread in
/// its culture, which is where the engine reads the culture, as a page's does.
/// </summary>
/// <param name="subject">The provider of a case's mask, culture and options; it throws what the provider throws for a
/// mask it refuses.</param>
/// <param name="editor">The editing field of a case's mask and culture.</param>
public sealed class MaskCorpusMeasurement(Func<MaskProviderCase, IMaskSubject> subject, Func<MaskEditingCase, IMaskEditor> editor)
{
    public const string WinformsSource = "dotnet/winforms@3248f2c4b8839706952bb7d863a0b2b957b745f7";

    /// <summary>The measurement over .NET's own provider, and winforms' composites over it.</summary>
    public static MaskCorpusMeasurement OfDotNet() => new(
        c => new ProviderSubject(ProviderSubject.Make(c.Mask, c.Culture, c.Options)),
        c => new MaskedTextBoxComposites(ProviderSubject.Make(c.Mask, c.Culture, MaskOptions.None)));

    /// <summary>The measurement over the SDK's engine and its composites.</summary>
    public static MaskCorpusMeasurement OfEngine() => new(EngineSubject.Of, EngineEditor.Of);

    public JsonObject Measure()
    {
        var cases = new JsonArray();
        foreach (var c in MaskCorpusCases.Provider) cases.Add(Measure(c));
        foreach (var c in MaskCorpusCases.Editing) cases.Add(Measure(c));
        return new JsonObject { ["winformsSource"] = WinformsSource, ["cases"] = cases };
    }

    public JsonObject Measure(MaskProviderCase c) => InCulture(c.Culture, () =>
    {
        var json = new JsonObject
        {
            ["kind"] = "provider", ["name"] = c.Name, ["mask"] = c.Mask, ["culture"] = c.Culture, ["options"] = c.Options.ToJson(),
        };
        IMaskSubject provider;
        try
        {
            provider = subject(c);
        }
        catch (Exception e)
        {
            json["construct"] = new JsonObject { ["exception"] = e.GetType().Name, ["message"] = e.Message };
            return json;
        }
        json["initial"] = Snapshot(provider);
        json["positions"] = Positions(provider);
        var steps = new JsonArray();
        foreach (var operation in c.Operations)
        {
            try
            {
                steps.Add(Run(provider, operation));
            }
            catch (Exception e)
            {
                steps.Add(new JsonObject { ["op"] = operation, ["exception"] = e.GetType().Name });
            }
        }
        json["steps"] = steps;
        json["positionsAfter"] = Positions(provider);
        return json;
    });

    public JsonObject Measure(MaskEditingCase c) => InCulture(c.Culture, () =>
    {
        var field = editor(c);
        var steps = new JsonArray();
        foreach (var step in c.Steps)
        {
            field.SelectionStart = step.SelectionStart;
            field.SelectionLength = step.SelectionLength;
            var before = field.ToString(true, true);
            string? rejected = null;
            void Rejected(string hint) => rejected = rejected is null ? hint : rejected + "," + hint;
            switch (step.Operation)
            {
                case "type": field.Type(step.Text![0], false, Rejected); break;
                case "overtype": field.Type(step.Text![0], true, Rejected); break;
                case "back": field.Delete(false, Rejected); break;
                case "delete": field.Delete(true, Rejected); break;
                case "paste": field.Paste(step.Text!, Rejected); break;
                case "setText": field.SetText(step.Text!, Rejected); break;
                default: throw new ArgumentException($"No editing operation '{step.Operation}'.");
            }
            steps.Add(new JsonObject
            {
                ["op"] = step.Operation, ["selectionStart"] = step.SelectionStart, ["selectionLength"] = step.SelectionLength,
                ["text"] = step.Text, ["before"] = before, ["after"] = field.ToString(true, true), ["caret"] = field.SelectionStart,
                ["rejected"] = rejected, ["maskCompleted"] = field.MaskCompleted, ["maskFull"] = field.MaskFull,
                ["raw"] = field.ToString(false, false), ["literalsOnly"] = field.ToString(false, true),
            });
        }
        return new JsonObject
        {
            ["kind"] = "editing", ["name"] = c.Name, ["mask"] = c.Mask, ["culture"] = c.Culture, ["steps"] = steps,
        };
    });

    /// <summary>The state the corpus compares after each operation.</summary>
    public static JsonObject Snapshot(IMaskSubject p) => new()
    {
        ["display"] = p.ToDisplayString(),
        ["toString"] = p.ToStringByItsFlags(),
        ["promptLiterals"] = p.ToString(true, true),
        ["literalsOnly"] = p.ToString(false, true),
        ["promptOnly"] = p.ToString(true, false),
        ["raw"] = p.ToString(false, false),
        ["ignorePassword"] = p.ToString(true, true, true, 0, p.Length),
        ["password"] = p.ToString(false, true, true, 0, p.Length),
        ["maskCompleted"] = p.MaskCompleted,
        ["maskFull"] = p.MaskFull,
        ["assigned"] = p.AssignedEditPositionCount,
        ["available"] = p.AvailableEditPositionCount,
        ["lastAssigned"] = p.LastAssignedPosition,
    };

    /// <summary>For every position and the one past the end: whether it is an edit position, and the three finds in
    /// both directions.</summary>
    public static JsonObject Positions(IMaskSubject p)
    {
        var edit = new JsonArray();
        var editForward = new JsonArray();
        var editBackward = new JsonArray();
        var assignedForward = new JsonArray();
        var assignedBackward = new JsonArray();
        var unassignedForward = new JsonArray();
        var unassignedBackward = new JsonArray();
        for (var i = 0; i <= p.Length; i++)
        {
            edit.Add(p.IsEditPosition(i));
            editForward.Add(p.FindEditPositionFrom(i, true));
            editBackward.Add(p.FindEditPositionFrom(i, false));
            assignedForward.Add(p.FindAssignedEditPositionFrom(i, true));
            assignedBackward.Add(p.FindAssignedEditPositionFrom(i, false));
            unassignedForward.Add(p.FindUnassignedEditPositionFrom(i, true));
            unassignedBackward.Add(p.FindUnassignedEditPositionFrom(i, false));
        }
        return new JsonObject
        {
            ["isEdit"] = edit, ["editFwd"] = editForward, ["editBack"] = editBackward, ["assignedFwd"] = assignedForward,
            ["assignedBack"] = assignedBackward, ["unassignedFwd"] = unassignedForward, ["unassignedBack"] = unassignedBackward,
        };
    }

    /// <summary>One operation, written as <see cref="MaskProviderCase"/> says, and the state after it.</summary>
    public static JsonObject Run(IMaskSubject p, string operation)
    {
        var kind = operation.Split(':', 2)[0];
        var outcome = kind switch
        {
            "add" => p.Add(Text(operation, 0)[0]),
            "addS" => p.Add(Text(operation, 0)),
            "insertAt" => p.InsertAt(Text(operation, 1)[0], Number(operation, 0)),
            "insertAtS" => p.InsertAt(Text(operation, 1), Number(operation, 0)),
            "replace" => p.Replace(Text(operation, 1)[0], Number(operation, 0)),
            "replaceR" => p.Replace(Text(operation, 2)[0], Number(operation, 0), Number(operation, 1)),
            "replaceS" => p.Replace(Text(operation, 1), Number(operation, 0)),
            "replaceSR" => p.Replace(Text(operation, 2), Number(operation, 0), Number(operation, 1)),
            "removeAt" => p.RemoveAt(Number(operation, 0), Number(operation, 0)),
            "removeRange" => p.RemoveAt(Number(operation, 0), Number(operation, 1)),
            "remove" => p.Remove(),
            "set" => p.Set(Text(operation, 0)),
            "clear" => p.Clear(),
            _ => throw new ArgumentException($"No provider operation '{operation}'."),
        };
        return new JsonObject
        {
            ["op"] = operation, ["ok"] = outcome.Ok, ["testPosition"] = outcome.TestPosition, ["hint"] = outcome.Hint,
            ["state"] = Snapshot(p),
        };
    }

    /// <summary>The <paramref name="index"/>-th number after the operation's name.</summary>
    private static int Number(string operation, int index) =>
        int.Parse(operation.Split(':')[index + 1], CultureInfo.InvariantCulture);

    /// <summary>What follows the operation's name and its <paramref name="numbers"/> numbers: the text, which may hold
    /// a colon.</summary>
    private static string Text(string operation, int numbers)
    {
        var at = operation.IndexOf(':');
        for (var n = 0; n < numbers; n++) at = operation.IndexOf(':', at + 1);
        return operation[(at + 1)..];
    }

    private static T InCulture<T>(string culture, Func<T> run)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return run();
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
