namespace eQuantic.UI.Primitives;

/// <summary>
/// One message between a page and the page it frames: what it is about, what it carries, and the
/// origin the browser says it came from.
/// <para>
/// Two strings and nothing richer, on purpose. A browser could carry any object it can clone, and
/// then the shape of a message would be whatever the sender's script happened to build, checked by
/// nobody. A <see cref="Kind"/> that names the message (<c>select</c>, <c>refresh</c>) and a
/// <see cref="Data"/> the app writes and reads (a target's key, or JSON the app versions itself)
/// keep the C# the contract on both sides. Underneath it travels as JSON.
/// </para>
/// <para>
/// <see cref="Origin"/> is the BROWSER's word, never the sender's: <c>scheme://host[:port]</c> of the
/// document that posted it, as the browser stamps every message. It is filled in on arrival, after
/// the message has already been checked against the origins the receiving side allows, so a callback
/// that reads it reads where the message came from, not where it claims to.
/// </para>
/// </summary>
/// <param name="Kind">What the message is about, named by the app.</param>
/// <param name="Data">What it carries, written and read by the app. Empty when it carries nothing.</param>
/// <param name="Origin">The origin of the document that posted it, as the browser reported it.</param>
public sealed record FrameMessage(string Kind, string Data, string Origin);
