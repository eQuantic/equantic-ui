namespace eQuantic.UI.Conformance.Tests.Masks;

/// <summary>
/// The provider's operations and state, by .NET's names, over whatever answers them: the real
/// <see cref="System.ComponentModel.MaskedTextProvider"/> (<see cref="ProviderSubject"/>) or the SDK's engine. The
/// corpus is measured through it from the first and checked through it against the second, so both are asked the
/// same questions in the same order.
/// </summary>
public interface IMaskSubject
{
    int Length { get; }
    bool MaskCompleted { get; }
    bool MaskFull { get; }
    int AssignedEditPositionCount { get; }
    int AvailableEditPositionCount { get; }
    int LastAssignedPosition { get; }

    string ToDisplayString();
    string ToString(bool includePrompt, bool includeLiterals);
    string ToString(bool ignorePasswordChar, bool includePrompt, bool includeLiterals, int startPosition, int length);
    /// <summary><c>ToString()</c>, by the provider's own <c>IncludePrompt</c> and <c>IncludeLiterals</c>.</summary>
    string ToStringByItsFlags();

    bool IsEditPosition(int position);
    int FindEditPositionFrom(int position, bool direction);
    int FindAssignedEditPositionFrom(int position, bool direction);
    int FindUnassignedEditPositionFrom(int position, bool direction);

    MaskOutcome Add(char input);
    MaskOutcome Add(string input);
    MaskOutcome InsertAt(char input, int position);
    MaskOutcome InsertAt(string input, int position);
    MaskOutcome Replace(char input, int position);
    MaskOutcome Replace(char input, int startPosition, int endPosition);
    MaskOutcome Replace(string input, int position);
    MaskOutcome Replace(string input, int startPosition, int endPosition);
    MaskOutcome RemoveAt(int startPosition, int endPosition);
    MaskOutcome Remove();
    MaskOutcome Set(string input);
    MaskOutcome Clear();
}
