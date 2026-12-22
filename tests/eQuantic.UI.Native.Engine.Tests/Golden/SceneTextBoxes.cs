using System.Globalization;
using System.Text;
using eQuantic.UI.Native.Components;
using eQuantic.UI.Native.Framework;
using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Engine.Tests.Golden;

/// <summary>
/// Where a scene's text stands, as Photon laid it out: the box of every <see cref="Text"/> node of the last frame, in dp
/// from <paramref name="origin"/>, the scene's top start corner in the window, in the order the frame holds them (the tree, then each overlay), one line a box.
/// It is the sidecar of a golden that a browser is compared with (<c>scripts/check-cross-target-goldens.cs</c>): the
/// picture alone says nothing of where a run of text is, since the check masks the glyphs, and the browser's DOM rect of
/// each run is held to the box written here.
/// </summary>
public sealed class SceneTextBoxes(PhotonHost host, Point origin)
{
    /// <summary>The sidecar's text: a header, then <c>x y width height</c>, a tab and the run's content, newlines written <c>\n</c>.</summary>
    public string Write()
    {
        var text = new StringBuilder();
        text.Append("# the text boxes of the scene as Photon laid it out, in dp: x y width height, a tab, the text\n");
        var frame = host.LastFrame!;
        foreach (var root in new[] { frame.Root }.Concat(frame.OverlayRoots))
            Walk(root, text, origin);
        return text.ToString();
    }

    private static void Walk(LayoutNode node, StringBuilder text, Point origin)
    {
        if (node.Source is Text { Content.Length: > 0 } run)
        {
            var b = node.Bounds;
            text.Append(string.Create(CultureInfo.InvariantCulture, $"{b.X - origin.X:0.##} {b.Y - origin.Y:0.##} {b.Width:0.##} {b.Height:0.##}\t"))
                .Append(run.Content.Replace("\\", "\\\\").Replace("\n", "\\n")).Append('\n');
        }
        foreach (var child in node.Children) Walk(child, text, origin);
    }
}
