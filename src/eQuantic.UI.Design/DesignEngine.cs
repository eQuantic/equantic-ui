namespace eQuantic.UI.Design;

/// <summary>
/// The one door to the engine: a request in, its response out, whichever host carries them.
/// <para>
/// The stdio host hands it one line at a time. A server may call it from concurrent requests: the engine holds its
/// session for the whole of each call, so two calls never interleave inside it. A server that edits several projects
/// holds one engine per project and per person editing it, since a session holds one person's unsaved buffers, and each
/// engine resolved from the container has a session of its own.
/// </para>
/// </summary>
public sealed class DesignEngine
{
    private readonly DesignSession _session;
    private readonly Dictionary<string, IDesignOperation> _operations = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <exception cref="InvalidOperationException">Two operations answer the same method.</exception>
    public DesignEngine(DesignSession session, IEnumerable<IDesignOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(operations);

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
    /// Answers <paramref name="request"/>. The request's buffers are applied before its operation runs, and stay applied
    /// when it fails, since they say what the author has open: every method reads the project, and a stale neighbour is a
    /// wrong answer. A request no operation answers changes nothing. How much a request may carry is the host's to limit,
    /// as a server's body limit does. Every failure answers the request it belongs to: an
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
                if (!_operations.TryGetValue(request.Method ?? "", out var operation))
                    throw new InvalidOperationException($"unknown method '{request.Method}'");
                _session.Require(parameters);
                _session.SyncBuffers(parameters.Buffers);

                return new DesignResponse { Id = request.Id, Result = operation.Invoke(_session, parameters) };
            }
            catch (Exception ex)
            {
                return new DesignResponse { Id = request.Id, Error = ex.Message };
            }
        }
    }
}
