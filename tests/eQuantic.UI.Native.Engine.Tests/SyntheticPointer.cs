using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static eQuantic.UI.Native.Shell.Windows.Win32;

namespace eQuantic.UI.Native.Engine.Tests;

/// <summary>
/// A finger or a pen Windows believes in, with no digitizer on the machine: <c>CreateSyntheticPointerDevice</c> makes
/// the device and <c>InjectSyntheticPointerInput</c> moves it, and the window under it hears what a person's would send.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed unsafe class SyntheticPointer : IDisposable
{
    private const uint FeedbackNone = 3;

    private const uint InRange = 0x0002;
    private const uint InContact = 0x0004;
    private const uint Down = 0x0001_0000;
    private const uint Update = 0x0002_0000;
    private const uint Up = 0x0004_0000;

    /// <summary>The pen's barrel button is held (<c>PEN_FLAG_BARREL</c>).</summary>
    private const uint Barrel = 0x0001;

    /// <summary><c>POINTER_INFO</c>, the head every kind of pointer shares.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PointerInfo
    {
        public uint Type;
        public uint Id;
        public uint Frame;
        public uint Flags;
        public IntPtr Device;
        public IntPtr Target;
        public POINT At;
        public POINT AtHimetric;
        public POINT AtRaw;
        public POINT AtHimetricRaw;
        public uint Time;
        public uint History;
        public int Data;
        public uint Keys;
        public ulong Performance;
        public int Button;
    }

    /// <summary><c>POINTER_TOUCH_INFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct TouchInfo
    {
        public PointerInfo Pointer;
        public uint Flags;
        public uint Mask;
        public RECT Contact;
        public RECT ContactRaw;
        public uint Orientation;
        public uint Pressure;
    }

    /// <summary><c>POINTER_PEN_INFO</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct PenInfo
    {
        public PointerInfo Pointer;
        public uint Flags;
        public uint Mask;
        public uint Pressure;
        public uint Rotation;
        public int TiltX;
        public int TiltY;
    }

    /// <summary><c>POINTER_TYPE_INFO</c>: the kind, and its information at the union's place on a 64-bit process.</summary>
    [StructLayout(LayoutKind.Explicit)]
    private struct TypeInfo
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public TouchInfo Touch;
        [FieldOffset(8)] public PenInfo Pen;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr CreateSyntheticPointerDevice(uint type, uint count, uint feedback);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool InjectSyntheticPointerInput(IntPtr device, TypeInfo* info, uint count);

    [DllImport("user32.dll")]
    private static extern void DestroySyntheticPointerDevice(IntPtr device);

    private readonly uint _type;
    private readonly IntPtr _device;

    private SyntheticPointer(uint type)
    {
        _type = type;
        _device = CreateSyntheticPointerDevice(type, 1, FeedbackNone);
        if (_device == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public static SyntheticPointer Finger() => new(PT_TOUCH);

    public static SyntheticPointer Pen() => new(PT_PEN);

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
        var info = new TypeInfo { Type = _type };
        var pointer = new PointerInfo { Type = _type, Flags = flags, At = at };
        if (_type == PT_TOUCH)
        {
            info.Touch = new TouchInfo
            {
                Pointer = pointer,
                Mask = 1,
                Contact = new RECT { Left = at.X - 2, Top = at.Y - 2, Right = at.X + 2, Bottom = at.Y + 2 },
            };
        }
        else
        {
            info.Pen = new PenInfo { Pointer = pointer, Flags = barrel ? Barrel : 0 };
        }
        if (!InjectSyntheticPointerInput(_device, &info, 1)) throw new Win32Exception(Marshal.GetLastPInvokeError());
    }

    public void Dispose() => DestroySyntheticPointerDevice(_device);
}
