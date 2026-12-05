using eQuantic.UI.Masking;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>The SDK's <see cref="MaskEngine"/>, asked through <see cref="IMaskSubject"/> the questions the corpus asked
/// .NET.</summary>
public sealed class EngineSubject : IMaskSubject
{
    internal MaskEngine Engine { get; }

    internal EngineSubject(MaskEngine engine) => Engine = engine;

    /// <summary>An engine of the case's mask and options, in the culture the thread is in.</summary>
    public static EngineSubject Of(MaskProviderCase c) => new(Make(c.Mask, c.Options));

    internal static MaskEngine Make(string mask, MaskOptions options)
    {
        var engine = new MaskEngine(mask, options.AllowPromptAsInput ?? true, options.PromptChar ?? '_',
            options.PasswordChar ?? '\0', options.AsciiOnly ?? false);
        if (options.ResetOnPrompt is { } resetOnPrompt) engine.ResetOnPrompt = resetOnPrompt;
        if (options.ResetOnSpace is { } resetOnSpace) engine.ResetOnSpace = resetOnSpace;
        if (options.SkipLiterals is { } skipLiterals) engine.SkipLiterals = skipLiterals;
        if (options.IncludeLiterals is { } includeLiterals) engine.IncludeLiterals = includeLiterals;
        if (options.IncludePrompt is { } includePrompt) engine.IncludePrompt = includePrompt;
        return engine;
    }

    public int Length => Engine.Length;
    public bool MaskCompleted => Engine.MaskCompleted;
    public bool MaskFull => Engine.MaskFull;
    public int AssignedEditPositionCount => Engine.AssignedEditPositionCount;
    public int AvailableEditPositionCount => Engine.AvailableEditPositionCount;
    public int LastAssignedPosition => Engine.LastAssignedPosition;

    public string ToDisplayString() => Engine.ToDisplayString();
    public string ToStringByItsFlags() => Engine.ToString();
    public string ToString(bool includePrompt, bool includeLiterals) => Engine.ToStringWith(includePrompt, includeLiterals);

    public string ToString(bool ignorePasswordChar, bool includePrompt, bool includeLiterals, int startPosition, int length) =>
        Engine.ToStringRange(ignorePasswordChar, includePrompt, includeLiterals, startPosition, length);

    public bool IsEditPosition(int position) => Engine.IsEditPosition(position);
    public int FindEditPositionFrom(int position, bool direction) => Engine.FindEditPositionFrom(position, direction);
    public int FindAssignedEditPositionFrom(int position, bool direction) => Engine.FindAssignedEditPositionFrom(position, direction);
    public int FindUnassignedEditPositionFrom(int position, bool direction) => Engine.FindUnassignedEditPositionFrom(position, direction);

    public MaskOutcome Add(char input) => Outcome(Engine.Add(input, out var at, out var hint), at, hint);
    public MaskOutcome Add(string input) => Outcome(Engine.AddString(input, out var at, out var hint), at, hint);
    public MaskOutcome InsertAt(char input, int position) => Outcome(Engine.InsertAt(input.ToString(), position, out var at, out var hint), at, hint);
    public MaskOutcome InsertAt(string input, int position) => Outcome(Engine.InsertAt(input, position, out var at, out var hint), at, hint);
    public MaskOutcome Replace(char input, int position) => Outcome(Engine.Replace(input, position, out var at, out var hint), at, hint);

    public MaskOutcome Replace(char input, int startPosition, int endPosition) =>
        Outcome(Engine.ReplaceRange(input, startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome Replace(string input, int position) => Outcome(Engine.ReplaceString(input, position, out var at, out var hint), at, hint);

    public MaskOutcome Replace(string input, int startPosition, int endPosition) =>
        Outcome(Engine.ReplaceStringRange(input, startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome RemoveAt(int startPosition, int endPosition) =>
        Outcome(Engine.RemoveAt(startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome Remove() => Outcome(Engine.Remove(out var at, out var hint), at, hint);
    public MaskOutcome Set(string input) => Outcome(Engine.Set(input, out var at, out var hint), at, hint);

    public MaskOutcome Clear()
    {
        Engine.Clear(out var hint);
        return Outcome(true, -2, hint);
    }

    private static MaskOutcome Outcome(bool ok, int testPosition, MaskResultHint hint) => new(ok, testPosition, hint.ToString());
}
