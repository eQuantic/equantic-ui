using eQuantic.UI.Primitives;

namespace TouchProbe;

/// <summary>Two fields and two buttons under a safe area, and what each heard written in the log.</summary>
public sealed class Pad : StatefulComponent
{
    private string _name = "";
    private string _city = "";
    private int _left;
    private int _right;

    public override VisualNode Build(ComponentContext context)
    {
        Console.WriteLine($"PROBE held {_name}/{_city} left {_left} right {_right}.");
        return new SafeArea(Column(gap: Space.S3, children:
        [
            TextInput(_name, v => SetState(() => _name = v), "Name"),
            TextInput(_city, v => SetState(() => _city = v), "City"),
            Row(gap: Space.S6, children:
            [
                Button("Left", onPressed: () => SetState(() => _left++)),
                Button("Right", onPressed: () => SetState(() => _right++)),
            ]),
        ]));
    }
}
