namespace eQuantic.UI.Primitives;

/// <summary>
/// A message a page posts to the document in a <see cref="WebFrame"/>: a <see cref="Kind"/> and its
/// <see cref="Data"/>, as <see cref="FrameMessage"/> carries them. A tree is built again and again, so
/// the post carries a <see cref="Version"/>, and the frame posts each version once: the same post
/// still in the tree after the next build sends nothing, and a new version sends again.
/// <para>
/// <em>How is it said elsewhere?</em> The browser's <c>postMessage</c> is a call on the frame's window.
/// Here the telling is data in the tree, as everything a component says to a realizer is, and the
/// version is what makes data an event, as <see cref="ScrollRequest"/> does for a scroll view.
/// </para>
/// </summary>
/// <param name="Version">Which post this is: each new one is sent once.</param>
/// <param name="Kind">What the message is about, named by the app.</param>
/// <param name="Data">What it carries, written and read by the app.</param>
public sealed record FramePost(int Version, string Kind, string Data);
