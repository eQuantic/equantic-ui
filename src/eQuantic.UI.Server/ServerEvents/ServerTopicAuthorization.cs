using eQuantic.UI.Primitives;

namespace eQuantic.UI.Server;

/// <summary>The server's answer to one subscription: the topic as the request met it, when it is
/// authorized, or why it is not. One or the other, never both and never neither: a record of two
/// nullable halves could say both, and its reader had a fallback for the answer that said neither.</summary>
internal union ServerTopicAuthorization(ServerTopicContext, ServerTopicRefusalReason);
