namespace eQuantic.UI.Code;

/// <summary>
/// The text a question is about: a number, the number of a text the server has, and what differs. Number 0 is the empty text, which
/// every editor starts from and every server has, so a whole text is what differs from that one.
/// </summary>
/// <param name="Revision">The text's own number.</param>
/// <param name="Since">The number of the text it is told from. The same as <paramref name="Revision"/> when the server has it.</param>
/// <param name="Change">What differs, or null when nothing does.</param>
/// <param name="Lines">How many lines it has.</param>
/// <param name="Length">How many characters it has. With <paramref name="Lines"/>, what tells a text that came out as another one.</param>
internal sealed record CodeTextAsked(int Revision, int Since, CodeLinesChange? Change, int Lines, int Length);
