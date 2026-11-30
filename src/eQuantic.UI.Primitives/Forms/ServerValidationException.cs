namespace eQuantic.UI.Primitives;

/// <summary>
/// A Server Action's arguments refused by their DataAnnotations (#1984): what the call throws in the page when
/// the server answers with .NET's validation problem, each failing path and its message an entry of
/// <see cref="Errors"/>, written in the page's culture.
/// <para>
/// A <c>catch (ServerValidationException e)</c> around an action call takes it, and
/// <see cref="FormController.SubmitAsync"/> takes it for a form, putting each message on the field its path names
/// with no code of the developer's.
/// </para>
/// </summary>
[TwinIsTranspiled]
public sealed class ServerValidationException : Exception
{
    /// <summary>The refusal, with the problem's title as its message and every failing path's messages.</summary>
    public ServerValidationException(string message, IReadOnlyList<FieldError> errors) : base(message) => Errors = errors;

    /// <summary>One entry per message, named by its path from the argument (<c>Name</c>,
    /// <c>Address.PostalCode</c>, <c>Items[0].Name</c>), a scalar argument by its parameter's name.</summary>
    public IReadOnlyList<FieldError> Errors { get; }
}
