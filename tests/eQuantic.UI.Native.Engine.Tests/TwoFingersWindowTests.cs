using System.Runtime.Versioning;
using eQuantic.UI.Primitives;
using FluentAssertions;
using static eQuantic.UI.Native.Engine.Tests.SyntheticPointer;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// Two fingers on a real Windows window (#3223), of one digitizer Windows believes in: each holds the key it landed on, and
/// lifting one presses that key alone.
/// <para>
/// Two, because Windows 11 keeps three and more for its own gestures while the person leaves "Three- and four-finger touch
/// gestures" on, as it comes, and no window hears them (<see cref="EveryFingerHoldsItsOwnTests"/> holds five on the host).
/// It also keeps two that rest until one moves or lifts, to see whether more follow, so nothing is asked of them before.
/// </para>
/// It takes the machine's pointer, so it runs only where the host allows it
/// (<see cref="PointerDrivenWindowsFactAttribute"/>).
/// </summary>
[SupportedOSPlatform("windows")]
public class TwoFingersWindowTests
{
    private const int Fingers = 2;

    private static readonly ColorToken Rest = new(Color.FromRgb(0x20, 0x60, 0x80));

    /// <summary>Two keys side by side, each inside a listener that says which pointer it heard.</summary>
    private sealed class Keys : StatefulComponent
    {
        private readonly object _gate = new();
        private readonly List<string> _pressed = [];
        private readonly List<(PointerPhase Phase, int Key, int Pointer)> _heard = [];

        public (string[] Pressed, (PointerPhase Phase, int Key, int Pointer)[] Heard) Take()
        {
            lock (_gate)
            {
                var taken = (_pressed.ToArray(), _heard.ToArray());
                _pressed.Clear();
                _heard.Clear();
                return taken;
            }
        }

        private void Hear(int key, PointerEvent e)
        {
            if (e.Kind != PointerKind.Touch) return;
            lock (_gate) _heard.Add((e.Phase, key, e.Pointer));
        }

        public override VisualNode Build(ComponentContext context)
        {
            var row = new Row();
            for (var i = 0; i < Fingers; i++)
            {
                var key = i;
                row.Add(new Listener(new Pressable(
                    new Box(new BoxStyle { Width = 200, Height = 200, Background = Rest }),
                    () =>
                    {
                        lock (_gate) _pressed.Add($"{key}");
                    }))
                {
                    OnPointerDown = e => Hear(key, e),
                    OnPointerUp = e => Hear(key, e),
                    OnPointerCancel = e => Hear(key, e),
                });
            }
            return row;
        }
    }

    [PointerDrivenWindowsFact]
    public void TwoFingers_HoldTwoKeys_AndEachLiftPressesItsOwn()
    {
        var page = new Keys();
        DrivenWindow.Run(page, 400, 200, window =>
        {
            using var hand = SyntheticPointer.Fingers(Fingers);
            var (left, right) = (window.OnScreen(100, 100), window.OnScreen(300, 100));
            void Tell((Shell.Windows.Win32.POINT At, Does What)? first, (Shell.Windows.Win32.POINT At, Does What)? second)
            {
                hand.Together(first, second);
                Thread.Sleep(40);
            }

            page.Take();
            Tell((left, Does.Press), null);
            Tell((left, Does.Stay), (right, Does.Press));
            Tell((left, Does.Stay), (right, Does.Stay));

            Tell((left, Does.Stay), (right, Does.Lift));
            Thread.Sleep(100);
            var (pressed, heard) = page.Take();
            pressed.Should().Equal(["1"], "the second finger lifted, and the first still holds its key");
            var pointer = heard[0].Pointer;
            var other = heard[1].Pointer;
            other.Should().NotBe(pointer, "each finger is a pointer of its own");
            heard.Should().Equal((PointerPhase.Down, 0, pointer), (PointerPhase.Down, 1, other), (PointerPhase.Up, 1, other));

            Tell((left, Does.Stay), null);
            Tell((left, Does.Lift), null);
            Thread.Sleep(100);
            (pressed, heard) = page.Take();
            pressed.Should().Equal("0");
            heard.Should().Equal((PointerPhase.Up, 0, pointer));
        });
    }
}
