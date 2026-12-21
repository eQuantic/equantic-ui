using Microsoft.Extensions.Options;

namespace eQuantic.UI.Design;

/// <summary>
/// The one door to the engine: a request in, its response out, whichever host carries them.
/// <para>
/// The stdio host hands it one line at a time. A server may call it from concurrent requests: the engine holds its
/// session for the whole of each call, so two calls never interleave inside it. A server that edits several projects
/// holds one engine per project, and each engine resolved from the container has a session of its own.
/// </para>
/// </summary>
public sealed class DesignEngine
{
    private readonly DesignSession _session;
    private readonly Dictionary<string, IDesignOperation> _operations = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();
    private readonly string[]? _roots;

    /// <exception cref="InvalidOperationException">
    /// Two operations answer the same method, or the options give neither <see cref="DesignEngineOptions.Roots"/> nor
    /// <see cref="DesignEngineOptions.AllowAnyPath"/>.
    /// </exception>
    public DesignEngine(DesignSession session, IEnumerable<IDesignOperation> operations, IOptions<DesignEngineOptions> options)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(operations);
        ArgumentNullException.ThrowIfNull(options);

        // Which paths a request may name is the host's decision, made once, and never a default: an engine inside a
        // server that forgot it would read any file its callers name.
        var settings = options.Value;
        if (!settings.AllowAnyPath && settings.Roots.Count == 0)
            throw new InvalidOperationException(
                "The design engine was given no roots: name the directories a request may read in " +
                "DesignEngineOptions.Roots, or set DesignEngineOptions.AllowAnyPath for a host whose caller is the " +
                "machine's own user.");
        _roots = settings.AllowAnyPath ? null : [.. settings.Roots];

        _session = session;
        foreach (var operation in operations)
        {
            if (_operations.TryGetValue(operation.Method, out var first))
                throw new InvalidOperationException(
                    $"Two design operations answer '{operation.Method}': " +
                    $"{first.GetType().FullName} and {operation.GetType().FullName}.");
            _operations.Add(operation.Method, operation);
        }
    }

    /// <summary>
    /// Answers <paramref name="request"/>. The request's buffers are applied first, since every method reads the
    /// project and a stale neighbour is a wrong answer, and every failure answers the request it belongs to: an
    /// engine that simply stopped replying would leave an editor waiting on a promise forever.
    /// </summary>
    public DesignResponse Handle(DesignRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        lock (_gate)
        {
            try
            {
                var parameters = request.Params ?? new DesignParams();
                if (_roots is not null && RequestPaths.Refusal(parameters, _roots) is { } refusal)
                    throw new InvalidOperationException(refusal);
                _session.SyncBuffers(parameters.Buffers);
                if (!_operations.TryGetValue(request.Method, out var operation))
                    throw new InvalidOperationException($"unknown method '{request.Method}'");

                return new DesignResponse { Id = request.Id, Result = operation.Invoke(_session, parameters) };
            }
            catch (Exception ex)
            {
                return new DesignResponse { Id = request.Id, Error = ex.Message };
            }
        }
    }
}
