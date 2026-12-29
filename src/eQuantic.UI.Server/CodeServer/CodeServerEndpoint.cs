using System.Text.Json;
using System.Threading.RateLimiting;
using eQuantic.UI.Code;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace eQuantic.UI.Server;

/// <summary>
/// The endpoint a page's code editor asks, one request for each question (<see cref="CodeQuestion"/>). In order: another site's request,
/// a body that is not JSON and one over the size its text may have are refused, the name is looked up and its rule decided, the
/// question waits for its turn, its text is made from the one kept, and the provider is asked through its contract. A question its page
/// left ends here too, and the provider's token says so.
/// </summary>
internal sealed class CodeServerEndpoint : IAsyncDisposable
{
    /// <summary>Where the questions are posted. The runtime's client sends to the same path, beside the Server Actions', so what lets
    /// those through lets these.</summary>
    public const string Path = "/api/_equantic/code";

    /// <summary>The most bytes a character of a text is in a question: three in UTF-8, or a line's own quotes and comma.</summary>
    internal const int BytesACharacter = 3;

    /// <summary>What a question has beside its text, with room to spare.</summary>
    internal const int BytesBesideTheText = 16 * 1024;

    /// <summary>The longest path an editor may ask about.</summary>
    private const int LongestPath = 512;

    private readonly IReadOnlyDictionary<string, ServedCodeName> _served;
    private readonly CodeServerEditors _editors;
    private readonly AllowedRequestOrigins _origins;
    private readonly CodeServerOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<CodeServerEndpoint> _logger;
    private readonly ConcurrencyLimiter _questions;

    public CodeServerEndpoint(IReadOnlyDictionary<string, ServedCodeName> served, CodeServerEditors editors, AllowedRequestOrigins origins,
        IOptions<CodeServerOptions> options, TimeProvider time, ILogger<CodeServerEndpoint> logger)
    {
        _served = served;
        _editors = editors;
        _origins = origins;
        _options = options.Value;
        _time = time;
        _logger = logger;
        _questions = new ConcurrencyLimiter(new ConcurrencyLimiterOptions
        {
            PermitLimit = _options.MaxConcurrentQuestions,
            // One waiting for each editor: its next question ends the one before.
            QueueLimit = _options.MaxEditors,
            QueueProcessingOrder = QueueProcessingOrder.NewestFirst,
        });
    }

    /// <summary>How many questions wait for their turn.</summary>
    internal long Waiting => _questions.GetStatistics()!.CurrentQueuedCount;

    /// <summary>Maps the endpoint, open to an anonymous request: who may ask is each name's own rule, and an app's fallback policy would
    /// otherwise refuse what the app opened to anyone.</summary>
    public static IEndpointRouteBuilder Map(IEndpointRouteBuilder endpoints, IReadOnlyList<Action<IEndpointConventionBuilder>> conventions)
    {
        var endpoint = endpoints.MapPost(Path, static (HttpContext http) => http.RequestServices.GetRequiredService<CodeServerEndpoint>().AnswerAsync(http));
        endpoint.AllowAnonymous();
        endpoint.RunInTheServedCulture();
        foreach (var convention in conventions) convention(endpoint);
        return endpoints;
    }

    private async Task AnswerAsync(HttpContext http)
    {
        if (!_origins.Allows(http.Request))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (await ReadAsync(http) is not { } question) return;
        if (!_served.TryGetValue(question.Served, out var served))
        {
            _logger.LogWarning("An editor asked for the code served as '{Name}', and the app serves none of that name.",
                AllowedRequestOrigins.ForLog(question.Served));
            http.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
        var editor = new CodeServerEditor(question.Served, question.Path, http);
        if (!await served.Rule.Requirement.AllowsAsync(editor, http))
        {
            http.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }
        if (question.Text?.Length > _options.MaxDocumentLength)
        {
            http.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        if (await InTurnAsync(question, served, editor, http) is not { } reply) return;
        http.Response.Headers.CacheControl = "no-store";
        await http.Response.WriteAsJsonAsync(reply, Json.EqJson.Options, http.RequestAborted);
    }

    /// <summary>The answer to <paramref name="question"/> once its turn comes, or null once it is refused. The turn ends with the
    /// answer and not with its writing, which takes as long as the browser that reads it does.</summary>
    private async Task<CodeReply?> InTurnAsync(CodeQuestion question, ServedCodeName served, CodeServerEditor editor, HttpContext http)
    {
        using var turn = await _questions.AcquireAsync(1, http.RequestAborted);
        // After the rule, which is what says who is asking: a policy may name a sign-in of its own.
        var kept = turn.IsAcquired
            ? _editors.Take(new CodeEditorKey(SignedInPerson.IdOf(http.User), question.Served, question.Path, question.Editor))
            : null;
        if (kept is null)
        {
            http.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            return null;
        }

        using var late = new CancellationTokenSource(_options.QuestionTimeout, _time);
        using var ending = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted, late.Token);
        try
        {
            return await ReplyAsync(question, served, editor, kept, ending.Token);
        }
        catch (OperationCanceledException) when (late.IsCancellationRequested && !http.RequestAborted.IsCancellationRequested)
        {
            _logger.LogWarning("What is served as '{Name}' took longer than {Timeout} over a question ({Ask}).", question.Served,
                _options.QuestionTimeout, question.Ask);
            http.Response.StatusCode = StatusCodes.Status504GatewayTimeout;
            return null;
        }
        finally
        {
            _editors.GiveBack(kept);
        }
    }

    private async Task<CodeReply> ReplyAsync(CodeQuestion question, ServedCodeName served, CodeServerEditor editor, KeptCodeEditor kept,
        CancellationToken cancellation)
    {
        var document = CodeDocument.Empty;
        if (question.Text is { } asked)
        {
            if (kept.TextOf(asked, out var holds) is not { } text) return new CodeReply(CodeReplyKind.Lost) { Holds = holds };
            document = text;
        }
        var provider = await kept.ProviderAsync(served, editor, cancellation);
        var reply = question.Introduce ? new CodeReply { Serves = KeptCodeEditor.ServesOf(provider) } : new CodeReply();
        var position = document.Clamp(question.Position);
        // What the page's half asks for is what the provider was said to answer, so a contract that is not there is answered with nothing.
        return (question.Ask, provider) switch
        {
            (CodeAsk.Completion, ICodeCompletionProvider completion) =>
                reply with { List = await ListAsync(completion, question, document, position, kept, cancellation) },
            (CodeAsk.Entry, ICodeCompletionProvider completion) when kept.EntryOf(question.List, question.Entry) is { } entry =>
                reply with { Entry = CodeListedEntry.Of(await completion.ResolveAsync(entry, cancellation)) },
            (CodeAsk.Hover, ICodeHoverProvider hover) =>
                reply with { Hover = await hover.HoverAsync(document, position, cancellation) },
            (CodeAsk.Signature, ICodeSignatureProvider signature) when question.Signature is { } context =>
                reply with { Signature = await signature.SignatureHelpAsync(document, position, context, cancellation) },
            (CodeAsk.Definitions, ICodeDefinitionProvider definitions) =>
                reply with { Places = await definitions.DefinitionsAsync(document, position, question.Definition, cancellation) },
            (CodeAsk.References, ICodeReferenceProvider references) =>
                reply with { Places = await references.ReferencesAsync(document, position, cancellation) },
            (CodeAsk.Symbols, ICodeSymbolProvider symbols) =>
                reply with { Symbols = await symbols.SymbolsAsync(document, cancellation) },
            (CodeAsk.Folds, ICodeFoldProvider folds) =>
                reply with { Folds = await folds.FoldsAsync(document, cancellation) },
            _ => reply,
        };
    }

    private async Task<CodeListing> ListAsync(ICodeCompletionProvider provider, CodeQuestion question, CodeDocument document,
        CodePosition position, KeptCodeEditor kept, CancellationToken cancellation)
    {
        var context = new CodeCompletionContext(question.Trigger, CodeLanguages.For(question.Language)) { Character = question.Character };
        var list = await provider.CompleteAsync(document, position, context, cancellation);
        var (items, isIncomplete) = CodeListing.Best(list, document, position, _options.MaxItems);
        kept.Keep(question.List, items);
        return CodeListing.Of(items, isIncomplete);
    }

    /// <summary>The question of <paramref name="http"/>, or null once it is refused.</summary>
    private async Task<CodeQuestion?> ReadAsync(HttpContext http)
    {
        if (!http.Request.HasJsonContentType())
        {
            http.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return null;
        }
        var most = _options.MaxDocumentLength * BytesACharacter + BytesBesideTheText;
        if (http.Request.ContentLength > most)
        {
            http.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return null;
        }
        // The app's own limit is for its uploads and its forms, and may be under what a text of the longest length takes.
        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit) limit.MaxRequestBodySize = most;
        try
        {
            var question = await JsonSerializer.DeserializeAsync<CodeQuestion>(new BoundedReadStream(http.Request.Body, most),
                Json.EqJson.Options, http.RequestAborted);
            if (question is { Served: { Length: > 0 and <= CodeServerBuilder.LongestName }, Path: { Length: <= LongestPath } }
                && question.Editor != Guid.Empty && (question.Text is null || question.Text is { Revision: > 0, Since: >= 0, Lines: > 0, Length: >= 0 }))
                return question;
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
        catch (JsonException)
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
        }
        catch (BadHttpRequestException refused)
        {
            http.Response.StatusCode = refused.StatusCode;
        }
        return null;
    }

    public ValueTask DisposeAsync() => _questions.DisposeAsync();
}
