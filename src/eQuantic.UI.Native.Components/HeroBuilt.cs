using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// The answer of a Hero's builder, as a component: one that throws is reported and described as any component's failure
/// is, by the window's boundary (#1452), and costs its own drawing alone.
/// </summary>
internal sealed class HeroBuilt(Func<VisualNode> builder) : StatelessComponent
{
    /// <summary>Whether the builder threw.</summary>
    public bool Threw { get; private set; }

    public override VisualNode Build(ComponentContext context)
    {
        Threw = true;
        var answer = builder();
        Threw = false;
        return answer;
    }
}
