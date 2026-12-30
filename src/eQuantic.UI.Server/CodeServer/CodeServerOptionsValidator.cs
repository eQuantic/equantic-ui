using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>Refuses, when the app starts, limits the code server cannot run with. Each would start cleanly and fail at a person's key:
/// no editor kept refuses every question, and a time of zero cancels every answer.</summary>
internal sealed class CodeServerOptionsValidator : IValidateOptions<CodeServerOptions>
{
    /// <summary>The longest wait a timer takes.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    /// <summary>The longest text whose question still has a size a request's limit can say.</summary>
    private const int LongestDocument = int.MaxValue / CodeServerEndpoint.BytesACharacter - CodeServerEndpoint.BytesBesideTheText;

    public ValidateOptionsResult Validate(string? name, CodeServerOptions options)
    {
        var failures = new List<string>();
        AtLeastOne(nameof(CodeServerOptions.MaxEditors), options.MaxEditors);
        AtLeastOne(nameof(CodeServerOptions.MaxItems), options.MaxItems);
        AtLeastOne(nameof(CodeServerOptions.MaxConcurrentQuestions), options.MaxConcurrentQuestions);
        if (options.MaxDocumentLength is < 1 or > LongestDocument)
            failures.Add(Failure(nameof(CodeServerOptions.MaxDocumentLength), options.MaxDocumentLength, $"at least 1 and at most {LongestDocument}"));
        AWait(nameof(CodeServerOptions.IdleTimeout), options.IdleTimeout);
        AWait(nameof(CodeServerOptions.QuestionTimeout), options.QuestionTimeout);
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);

        void AtLeastOne(string setting, int value)
        {
            if (value < 1) failures.Add(Failure(setting, value, "at least 1"));
        }

        void AWait(string setting, TimeSpan value)
        {
            if (value <= TimeSpan.Zero || value > Longest) failures.Add(Failure(setting, value, $"longer than zero and no longer than {Longest}"));
        }
    }

    private static string Failure(string setting, object value, string expected) =>
        $"{CodeServerOptions.SectionName}:{setting} is {value}, and it must be {expected}.";
}
