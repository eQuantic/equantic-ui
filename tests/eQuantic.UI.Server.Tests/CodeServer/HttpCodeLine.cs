using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using eQuantic.UI.Code;
using eQuantic.UI.Server.Json;

namespace eQuantic.UI.Server.Tests.CodeServer;

/// <summary>A line to a code server over HTTP, as the browser's is: a question posted as JSON, its answer read back, and a status with
/// no answer in it read by <see cref="CodeReply.OfStatus"/>. It keeps what it sent.</summary>
internal sealed class HttpCodeLine(HttpClient client) : ICodeServerLine
{
    private readonly List<(CodeQuestion Question, int Bytes)> _sent = [];
    private readonly SemaphoreSlim _answered = new(0);

    /// <summary>Where the next question goes. A test that restarts the server points it at the new one.</summary>
    public HttpClient Client { get; set; } = client;

    /// <summary>Where the next questions go, one each, before <see cref="Client"/> is asked again: a balancer's choice, which a page does
    /// not see.</summary>
    public Queue<HttpClient> Turns { get; } = new();

    /// <summary>Who is signed in.</summary>
    public string? User { get; set; }

    /// <summary>The questions sent, with the bytes each took.</summary>
    public IReadOnlyList<(CodeQuestion Question, int Bytes)> Sent
    {
        get
        {
            lock (_sent) return [.. _sent];
        }
    }

    /// <summary>The bytes of the last answer.</summary>
    public int LastAnswer { get; private set; }

    /// <summary>Waits for <paramref name="count"/> more answers.</summary>
    public async Task AnsweredAsync(int count)
    {
        for (var i = 0; i < count; i++)
            if (!await _answered.WaitAsync(TimeSpan.FromMinutes(1))) throw new TimeoutException("The server never answered.");
    }

    public async Task<CodeReply> AskAsync(CodeQuestion question, CancellationToken cancellation)
    {
        var written = JsonSerializer.SerializeToUtf8Bytes(question, EqJson.Options);
        lock (_sent) _sent.Add((question, written.Length));
        using var request = new HttpRequestMessage(HttpMethod.Post, CodeServerEndpoint.Path) { Content = new ByteArrayContent(written) };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        if (User is not null) request.Headers.Add("X-User", User);
        try
        {
            using var response = await (Turns.TryDequeue(out var turn) ? turn : Client).SendAsync(request, cancellation);
            var answer = await response.Content.ReadAsByteArrayAsync(cancellation);
            LastAnswer = answer.Length;
            if (response.StatusCode == HttpStatusCode.OK) return JsonSerializer.Deserialize<CodeReply>(answer, EqJson.Options)!;
            return CodeReply.OfStatus((int)response.StatusCode)
                   ?? throw new HttpRequestException($"The code server answered {(int)response.StatusCode}.");
        }
        finally
        {
            _answered.Release();
        }
    }
}
