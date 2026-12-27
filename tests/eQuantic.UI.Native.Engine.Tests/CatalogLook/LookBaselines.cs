namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// THE BASELINES OF THE CENSUS, held against what it found (#2567): one file per family, read from where the customization
/// baselines say the families are. What the census names is a key (<c>Component  Node.Member  Value</c>,
/// <c>Component  draws no look</c>, <c>Record.Member  moves nothing</c>) and the NAME of the family that owns it; this says
/// what is wrong between the two, and, when asked to regenerate, removes the lines no longer found first and then judges what
/// is left, so that a run of the regenerator is itself a run that can pass.
/// </summary>
internal sealed class LookBaselines(string? customization = null, string? looks = null)
{
    /// <summary>The families, read now: every call reads the files as they are.</summary>
    public IReadOnlyList<LookFamily> Families() => LookFamily.ReadAll(customization, looks);

    /// <summary>The family that owns each component by name, and the components more than one family owns.</summary>
    public (Dictionary<string, string> Owner, List<string> Twice) Owners()
    {
        var owner = new Dictionary<string, string>(StringComparer.Ordinal);
        var twice = new List<string>();
        foreach (var family in Families())
            foreach (var name in family.Owns)
                if (!owner.TryAdd(name, family.Name)) twice.Add($"{name}: {owner[name]} and {family.Name}");
        return (owner, twice);
    }

    /// <summary>
    /// Why the baselines and the census disagree, as failures by what is wrong, each with its lines; empty when they agree.
    /// <paramref name="named"/> is each key the census named and the name of the family that owns it (null when none does, which
    /// <paramref name="unowned"/> already says). A census that is <paramref name="blind"/> to something does not regenerate:
    /// the lines of what it cannot see would read as no longer found, and be removed.
    /// </summary>
    public Dictionary<string, List<string>> Check(IReadOnlyDictionary<string, string?> named, List<string> unowned, bool update,
        IReadOnlyList<string> blind)
    {
        var (_, twice) = Owners();
        var failures = new Dictionary<string, List<string>>
        {
            ["the census is blind to something, so no look it names is the whole of them and the regenerator would remove what it cannot see"] = [.. blind],
        };
        if (update && blind.Count == 0)
            foreach (var family in Families())
                family.Shrink(named.Where(pair => pair.Value == family.Name).Select(pair => pair.Key).ToHashSet(StringComparer.Ordinal));

        var families = Families();
        var listed = families.SelectMany(family => family.Lines.Values.Select(line => (line, family))).ToList();
        var folder = looks ?? LookFamily.Folder();
        failures["a component or a slot record belongs to no family: add the component to the `# owns:` line of its customization file, or declare the record with `# slots:`"] = unowned;
        failures["a component is owned by more than one family"] = twice;
        failures["a baseline file has no customization family of its name, so nothing reads it"] = Directory.Exists(folder)
            ? [.. Directory.EnumerateFiles(folder, "*.baseline.txt").Select(path => System.IO.Path.GetFileName(path)!).Where(file => families.All(family => family.Name != file))]
            : [];
        failures["a line repeats one above it"] = [.. families.SelectMany(family => family.Repeated)];
        failures["a look no slot moves is no line of its family's baseline: take it from the slot (a member the component reads), or add the line BY HAND with the slice that moves it, or `kept:` and why"]
            = [.. named.Where(pair => pair.Value is not null && families.Single(family => family.Name == pair.Value).Lines.ContainsKey(pair.Key) is false)
                .Select(pair => $"{pair.Value}: {pair.Key}  <reason>")];
        failures["a line sits in a family that does not own what it names"]
            = [.. listed.Where(item => named.TryGetValue(item.line.Key, out var owner) && owner is not null && owner != item.family.Name)
                .Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}")];
        failures["a line the census no longer finds: regenerate (EQ_UPDATE_CATALOG_LOOK=1), which removes it and writes nothing"]
            = [.. listed.Where(item => !named.ContainsKey(item.line.Key)).Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}")];
        failures["a line's reason names no slice (`#N`) and says no `kept:` and why"]
            = [.. listed.Where(item => !LookFamily.Decided.IsMatch(item.line.Reason))
                .Select(item => $"{item.family.Name}:{item.line.Number}  {item.line.Key}  {item.line.Reason}")];
        return failures.Where(pair => pair.Value.Count > 0).ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
