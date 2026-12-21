using System.Text;
using System.Text.Json;
using eQuantic.UI.Design;
using Microsoft.Extensions.DependencyInjection;

// The stdio host of the design engine: one request per line in, one response per line out. Everything the
// protocol means is the engine's (eQuantic.UI.Design); this file only carries lines.
//
// STDOUT IS THE PROTOCOL. The compiler and the helpers it calls write progress to Console.Out, and
// a single stray line of prose in the middle of the stream desynchronises the reader for the rest of
// the session. So the console is redirected to stderr — where the extension surfaces it as a log —
// and the real stdout is kept privately for responses.
var protocol = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = false };
Console.SetOut(Console.Error);

// Any path: this host's caller is the VS Code extension of the machine's own user, opening that user's projects
// wherever they are. A host whose callers are not the machine's user names its roots instead.
using var services = new ServiceCollection().AddDesignEngine(options => options.AllowAnyPath = true).BuildServiceProvider();
var engine = services.GetRequiredService<DesignEngine>();

var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
var json = new JsonSerializerOptions { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

while (await input.ReadLineAsync() is { } line)
{
    if (line.Length == 0) continue;

    DesignRequest? request = null;
    DesignResponse response;
    try
    {
        request = JsonSerializer.Deserialize<DesignRequest>(line, json)
                  ?? throw new InvalidOperationException("empty request");

        // shutdown ends THIS loop, which an engine inside a server does not have: it is the host's, not an
        // operation of the engine.
        response = request.Method == "shutdown"
            ? new DesignResponse { Id = request.Id, Result = "bye" }
            : engine.Handle(request);
    }
    catch (Exception ex)
    {
        // A line that is not a request still gets an answer. A host that simply stops replying leaves the
        // editor waiting forever on a promise, which reads as "the preview hung".
        response = new DesignResponse { Id = request?.Id ?? 0, Error = ex.Message };
    }

    await protocol.WriteLineAsync(JsonSerializer.Serialize(response, json));
    await protocol.FlushAsync();

    if (request?.Method == "shutdown") break;
}

return 0;
