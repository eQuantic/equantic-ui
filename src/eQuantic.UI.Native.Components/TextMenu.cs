using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The menu of the text a finger selected, as the host says it after a frame (<see cref="PhotonHost.TextMenu"/>, #3432). The
/// shell opens the platform's own, over <paramref name="Over"/> and with <paramref name="Commands"/>, in the words of the phone.
/// </summary>
/// <param name="Over">What the menu stands over, in window coordinates: the selection with its handles, or the caret.</param>
/// <param name="Commands">What has something to do, and at least one of them has.</param>
public readonly record struct TextMenu(Rect Over, TextCommands Commands);
