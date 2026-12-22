using System.ComponentModel;
using System.Globalization;

namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>The real <see cref="MaskedTextProvider"/> of .NET, asked through <see cref="IMaskSubject"/>: the corpus's
/// oracle.</summary>
public sealed class ProviderSubject(MaskedTextProvider provider) : IMaskSubject
{
    public MaskedTextProvider Provider { get; } = provider;

    /// <summary>A provider of <paramref name="mask"/> in <paramref name="culture"/> with the case's options, built as
    /// <c>MaskedTextBox</c> builds one: the constructor's four, then the properties.</summary>
    public static MaskedTextProvider Make(string mask, string culture, MaskOptions options)
    {
        var provider = new MaskedTextProvider(mask, CultureInfo.GetCultureInfo(culture),
            options.AllowPromptAsInput ?? true, options.PromptChar ?? '_', options.PasswordChar ?? '\0',
            options.AsciiOnly ?? false);
        if (options.ResetOnPrompt is { } resetOnPrompt) provider.ResetOnPrompt = resetOnPrompt;
        if (options.ResetOnSpace is { } resetOnSpace) provider.ResetOnSpace = resetOnSpace;
        if (options.SkipLiterals is { } skipLiterals) provider.SkipLiterals = skipLiterals;
        if (options.IncludeLiterals is { } includeLiterals) provider.IncludeLiterals = includeLiterals;
        if (options.IncludePrompt is { } includePrompt) provider.IncludePrompt = includePrompt;
        return provider;
    }

    public int Length => Provider.Length;
    public bool MaskCompleted => Provider.MaskCompleted;
    public bool MaskFull => Provider.MaskFull;
    public int AssignedEditPositionCount => Provider.AssignedEditPositionCount;
    public int AvailableEditPositionCount => Provider.AvailableEditPositionCount;
    public int LastAssignedPosition => Provider.LastAssignedPosition;

    public string ToDisplayString() => Provider.ToDisplayString();
    public string ToStringByItsFlags() => Provider.ToString();
    public string ToString(bool includePrompt, bool includeLiterals) => Provider.ToString(includePrompt, includeLiterals);

    public string ToString(bool ignorePasswordChar, bool includePrompt, bool includeLiterals, int startPosition, int length) =>
        Provider.ToString(ignorePasswordChar, includePrompt, includeLiterals, startPosition, length);

    public bool IsEditPosition(int position) => Provider.IsEditPosition(position);
    public int FindEditPositionFrom(int position, bool direction) => Provider.FindEditPositionFrom(position, direction);
    public int FindAssignedEditPositionFrom(int position, bool direction) => Provider.FindAssignedEditPositionFrom(position, direction);
    public int FindUnassignedEditPositionFrom(int position, bool direction) => Provider.FindUnassignedEditPositionFrom(position, direction);

    public MaskOutcome Add(char input) => Outcome(Provider.Add(input, out var at, out var hint), at, hint);
    public MaskOutcome Add(string input) => Outcome(Provider.Add(input, out var at, out var hint), at, hint);
    public MaskOutcome InsertAt(char input, int position) => Outcome(Provider.InsertAt(input, position, out var at, out var hint), at, hint);
    public MaskOutcome InsertAt(string input, int position) => Outcome(Provider.InsertAt(input, position, out var at, out var hint), at, hint);
    public MaskOutcome Replace(char input, int position) => Outcome(Provider.Replace(input, position, out var at, out var hint), at, hint);

    public MaskOutcome Replace(char input, int startPosition, int endPosition) =>
        Outcome(Provider.Replace(input, startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome Replace(string input, int position) => Outcome(Provider.Replace(input, position, out var at, out var hint), at, hint);

    public MaskOutcome Replace(string input, int startPosition, int endPosition) =>
        Outcome(Provider.Replace(input, startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome RemoveAt(int startPosition, int endPosition) =>
        Outcome(Provider.RemoveAt(startPosition, endPosition, out var at, out var hint), at, hint);

    public MaskOutcome Remove() => Outcome(Provider.Remove(out var at, out var hint), at, hint);
    public MaskOutcome Set(string input) => Outcome(Provider.Set(input, out var at, out var hint), at, hint);

    public MaskOutcome Clear()
    {
        Provider.Clear(out var hint);
        return Outcome(true, -2, hint);
    }

    private static MaskOutcome Outcome(bool ok, int testPosition, MaskedTextResultHint hint) => new(ok, testPosition, hint.ToString());
}
