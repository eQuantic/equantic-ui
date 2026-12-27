namespace eQuantic.UI.Design;

/// <summary>
/// One method of the design protocol: what <see cref="DesignEngine"/> runs when a request names
/// <see cref="Method"/>.
/// <para>
/// The engine's own operations are registered by <see cref="DesignEngineExtensions.AddDesignEngine"/>. A host
/// registers one of its own beside them, <c>services.AddSingleton&lt;IDesignOperation, MyOperation&gt;()</c>, and
/// the engine reaches it exactly as it reaches a built-in one. Two operations answering one method stop the
/// engine from being built, so a host that meant to replace a built-in one hears it before the first request.
/// </para>
/// </summary>
public interface IDesignOperation
{
    /// <summary>The request's <c>method</c> this operation answers, compared ordinally.</summary>
    string Method { get; }

    /// <summary>
    /// Answers one request against <paramref name="session"/>. The engine has already applied the request's
    /// buffers, holds the session for the whole call, and turns an exception into the response's error.
    /// </summary>
    object Invoke(DesignSession session, DesignParams parameters);
}
