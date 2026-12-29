using eQuantic.UI.Native.Engine;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Components;

/// <summary>
/// Heroes (#1561): each is drawn where it stands, as its child, and says where that was. Which of them fly is known only
/// once the frame's whole tree is drawn, its layers included, so <see cref="HeroClock"/> draws the place of one that does
/// over again then.
/// </summary>
internal sealed partial class EmitVisitor
{
    private void EmitHero(Hero node, EmitState s)
    {
        if (s.Motion.Heroes is not { } heroes || NodeStates.For<HeroState>(s.Node.Element) is not { } hero)
        {
            Descend(s);
            return;
        }
        var place = s.Builder.Place;
        Descend(s);
        heroes.Drew(hero, node, s, place);
    }

    /// <summary>What <paramref name="hero"/>'s child looks like where its last frame drew it, at rest and outside every clip
    /// around it: the picture a flight is drawn with.</summary>
    internal HeroDrawing PictureOf(HeroState hero)
    {
        var (s, transform) = (hero.Drawn, hero.Place.Transform);
        var picture = new DisplayListBuilder();
        picture.PushTransform(transform);
        EmitStill(s, hero.Look, picture);
        picture.Pop();
        return new HeroDrawing(picture.PictureFrom(0), transform.TransformBounds(s.Node.Bounds));
    }
}
