using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A finger, a pen or a touchpad Windows believes in, with no digitizer on the machine: <c>CreateSyntheticPointerDevice</c>
/// makes the device and <c>InjectSyntheticPointerInput</c> moves it, and the window under it hears what a person's would send.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class SyntheticPointer : IDisposable
{
    private const uint FeedbackNone = 3;

    private const uint InRange = 0x0002;
    private const uint InContact = 0x0004;

    /// <summary>The finger is there on purpose and no palm (<c>POINTER_FLAG_CONFIDENCE</c>): a touchpad's without it does
    /// nothing.</summary>
    private const uint OnPurpose = 0x4000;
    private const uint Down = 0x0001_0000;
    private const uint Update = 0x0002_0000;
    private const uint Up = 0x0004_0000;

    /// <summary>The pen's barrel button is held (<c>PEN_FLAG_BARREL</c>).</summary>
    private const uint Barrel = 0x0001;

    /// <summary><c>POINTER_TOUCH_INFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct TouchInfo
    {
        public POINTER_INFO Pointer;
        public uint Flags;
        public uint Mask;
        public RECT Contact;
        public RECT ContactRaw;
        public uint Orientation;
        public uint Pressure;
    }

    /// <summary><c>POINTER_TYPE_INFO</c>: the kind, and its information at the union's place on a 64-bit process.</summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct TypeInfo
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public TouchInfo Touch;
        [FieldOffset(8)] public POINTER_PEN_INFO Pen;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateSyntheticPointerDevice(uint type, uint count, uint feedback);

    /// <summary><c>SYNTHETIC_DEVICE_CREATION_PARAMS</c>, with the device's size in hundredths of a millimetre.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct CreationParams
    {
        public uint Type;
        public uint Count;
        public uint Feedback;
        public IntPtr Monitor;
        public uint Width;
        public uint Height;
        public uint Options;
    }

    /// <summary>Makes a touchpad, which the older function cannot: it has a size of its own. Windows 11 24H2.</summary>
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateSyntheticPointerDevice2(CreationParams* from);

    /// <summary>The size is given (<c>SDCO_PHYSICAL_SIZE</c>).</summary>
    private const uint HasASize = 1;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InjectSyntheticPointerInput(IntPtr device, TypeInfo* info, uint count);

    [DllImport("user32.dll")]
    private static extern void DestroySyntheticPointerDevice(IntPtr device);

    /// <summary>What the pen says of itself from here on (#1669); null says none of it, as a plain stylus.</summary>
    public (uint Pressure, int TiltX, int TiltY, uint Rotation)? Reads { get; set; }

    private readonly uint _type;
    private readonly IntPtr _device;

    private SyntheticPointer(uint type, uint count = 1)
    {
        _type = type;
        if (type == PT_TOUCHPAD)
        {
            var touchpad = new CreationParams
            {
                Type = type, Count = count, Feedback = FeedbackNone, Width = 10_000, Height = 6_000, Options = HasASize,
            };
            _device = CreateSyntheticPointerDevice2(&touchpad);
        }
        else _device = CreateSyntheticPointerDevice(type, count, FeedbackNone);
        if (_device == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public static SyntheticPointer Finger() => new(PT_TOUCH);

    /// <summary>A hand of <paramref name="count"/> fingers, told together (<see cref="Together"/>) as a digitizer tells
    /// them.</summary>
    public static SyntheticPointer Fingers(int count) => new(PT_TOUCH, (uint)count);

    public static SyntheticPointer Pen() => new(PT_PEN);

    /// <summary>A touchpad of 100 by 60 mm. Its fingers are told together (<see cref="Together"/>), each in hundredths of a
    /// millimetre of it, and they move what the cursor is over.</summary>
    public static SyntheticPointer Touchpad() => new(PT_TOUCHPAD, 5);

    /// <summary>One report of a hand: where each finger is and what it does, by its place in the hand. One that lifted is
    /// null from then on.</summary>
    public void Together(params (POINT At, Does What)?[] fingers)
    {
        var infos = stackalloc TypeInfo[fingers.Length];
        var count = 0;
        for (var i = 0; i < fingers.Length; i++)
        {
            if (fingers[i] is not { } finger) continue;
            var flags = finger.What switch
            {
                Does.Press => InRange | InContact | Down,
                Does.Stay => InRange | InContact | Update,
                _ => Up,
            };
            infos[count++] = _type == PT_TOUCHPAD ? OnTheTouchpad(finger.At, flags | OnPurpose, (uint)i)
                : Touching(finger.At, flags, (uint)i);
        }
        if (!InjectSyntheticPointerInput(_device, infos, (uint)count)) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    /// <summary>What a finger of a hand does in one report.</summary>
    public enum Does
    {
        Press,
        Stay,
        Lift,
    }

    private static TypeInfo Touching(POINT at, uint flags, uint id = 0) => new()
    {
        Type = PT_TOUCH,
        Touch = new TouchInfo
        {
            Pointer = new POINTER_INFO { Type = PT_TOUCH, Id = id, Flags = flags, At = at },
            Mask = 1,
            Contact = new RECT { Left = at.X - 2, Top = at.Y - 2, Right = at.X + 2, Bottom = at.Y + 2 },
        },
    };

    private static TypeInfo OnTheTouchpad(POINT at, uint flags, uint id) => new()
    {
        Type = PT_TOUCHPAD,
        Touch = new TouchInfo
        {
            Pointer = new POINTER_INFO { Type = PT_TOUCHPAD, Id = id, Flags = flags, AtHimetric = at, AtHimetricRaw = at },
        },
    };

    public void PressAt(POINT at, bool barrel = false) => Inject(at, InRange | InContact | Down, barrel);

    public void MoveTo(POINT at) => Inject(at, InRange | InContact | Update);

    /// <summary>Lifts it off the surface and out of the digitizer's range.</summary>
    public void LiftAt(POINT at, bool barrel = false) => Inject(at, Up, barrel);

    /// <summary>Presses at <paramref name="at"/> and stays there for <paramref name="time"/>.</summary>
    public void HoldAt(POINT at, TimeSpan time)
    {
        PressAt(at);
        HoldStill(at, time);
    }

    /// <summary>Stays pressed at <paramref name="at"/> for <paramref name="time"/>, saying so all along as a digitizer
    /// does: Windows takes away a pointer that says nothing.</summary>
    public void HoldStill(POINT at, TimeSpan time)
    {
        for (var waited = TimeSpan.Zero; waited < time; waited += TimeSpan.FromMilliseconds(40))
        {
            Thread.Sleep(40);
            MoveTo(at);
        }
    }

    /// <summary>A pen over the surface, touching nothing.</summary>
    public void HoverAt(POINT at) => Inject(at, InRange | Update);

    /// <summary>Presses at <paramref name="from"/>, goes to <paramref name="to"/> in moves a hand would make, and lifts
    /// there.</summary>
    public void Drag(POINT from, POINT to, int steps = 20)
    {
        PressAt(from);
        Thread.Sleep(30);
        for (var step = 1; step <= steps; step++)
        {
            MoveTo(new POINT
            {
                X = from.X + (to.X - from.X) * step / steps,
                Y = from.Y + (to.Y - from.Y) * step / steps,
            });
            Thread.Sleep(12);
        }
        LiftAt(to);
    }

    private void Inject(POINT at, uint flags, bool barrel = false)
    {
        TypeInfo info;
        if (_type == PT_TOUCH) info = Touching(at, flags);
        else
        {
            info = new TypeInfo { Type = _type };
            info.Pen = new POINTER_PEN_INFO
            {
                Pointer = new POINTER_INFO { Type = _type, Flags = flags, At = at },
                Flags = barrel ? Barrel : 0,
            };
            if (Reads is { } reads)
            {
                info.Pen.Mask = PEN_MASK_PRESSURE | PEN_MASK_TILT_X | PEN_MASK_TILT_Y | PEN_MASK_ROTATION;
                (info.Pen.Pressure, info.Pen.TiltX, info.Pen.TiltY, info.Pen.Rotation) = reads;
            }
        }
        if (!InjectSyntheticPointerInput(_device, &info, 1)) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public void Dispose() => DestroySyntheticPointerDevice(_device);
}
