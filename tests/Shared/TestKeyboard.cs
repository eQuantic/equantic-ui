using eQuantic.UI.Primitives;

namespace eQuantic.UI.Tests;

/// <summary>
/// The keyboard of a model no realizer draws (#1900): a <see cref="FocusManager"/> over the nodes a test names, each a stop
/// of its own, moved from one to another as a realizer moves it. A node tells its model through the manager alone, so a
/// test that calls the model by hand would prove a path nothing takes.
/// </summary>
internal sealed class TestKeyboard
{
    private readonly FocusManager _manager = new(leavesViewAtRoot: false, _ => default);

    /// <summary>A keyboard over <paramref name="nodes"/>, held by none of them yet.</summary>
    public TestKeyboard(params FocusNode[] nodes) =>
        _manager.Attach([.. nodes.Select(node => new TraversalStop(node, [new FocusAttachment(node, null, false)], TakesText: true))]);

    /// <summary>A keyboard held by <paramref name="node"/> already, that <paramref name="others"/> may ask for.</summary>
    public static TestKeyboard On(FocusNode node, params FocusNode[] others)
    {
        var keyboard = new TestKeyboard([node, .. others]);
        keyboard.MovesTo(node);
        return keyboard;
    }

    /// <summary>The keyboard goes to <paramref name="node"/>, whatever moved it.</summary>
    public void MovesTo(FocusNode node) => _manager.Focused(node);

    /// <summary>The keyboard goes somewhere none of the nodes is.</summary>
    public void Leaves() => _manager.Focused(null);

    /// <summary>The node that asked for the keyboard since this was last read, or null when none did.</summary>
    public FocusNode? AskedFor() => _manager.TakeRequest()?.To as FocusNode;
}
