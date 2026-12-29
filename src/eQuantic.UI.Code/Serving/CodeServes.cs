namespace eQuantic.UI.Code;

/// <summary>What the object served answers, which an editor knows before it asks: the contracts it has, and the characters that open
/// its lists and its notes.</summary>
/// <param name="Asks">The questions it answers.</param>
/// <param name="Completes">The characters that open a list.</param>
/// <param name="Signs">The characters that open a call's signatures.</param>
/// <param name="SignsAgain">The characters that ask for them again while they show.</param>
internal sealed record CodeServes(IReadOnlyList<CodeAsk> Asks, IReadOnlyList<char> Completes, IReadOnlyList<char> Signs,
    IReadOnlyList<char> SignsAgain);
