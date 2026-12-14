using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>
/// OLE's <c>VARIANT</c>, in the one shape this bridge writes: a type tag, three reserved words, and a union
/// two pointers wide, so it is 16 bytes on a 32-bit process and 24 on a 64-bit one, as <c>oaidl.h</c> lays
/// it out. <see cref="Write"/> is the one place a <see cref="UiaValue"/> becomes one.
/// </summary>
[StructLayout(LayoutKind.Sequential)]
internal unsafe struct UiaVariant
{
    private const ushort Empty = 0;      // VT_EMPTY
    private const ushort Integer = 3;    // VT_I4
    private const ushort Number = 5;     // VT_R8
    private const ushort Text = 8;       // VT_BSTR
    private const ushort Boolean = 11;   // VT_BOOL
    private const ushort Unknown = 13;   // VT_UNKNOWN

    public ushort Type;
    private ushort _reserved1;
    private ushort _reserved2;
    private ushort _reserved3;
    private IntPtr _data;
    private IntPtr _record;

    /// <summary>
    /// Writes <paramref name="value"/> into <paramref name="into"/>. A text is a <c>BSTR</c> the variant owns:
    /// UI Automation frees what a provider answers, and a variant the bridge passes to an event it frees itself
    /// (<see cref="Clear"/>).
    /// </summary>
    public static void Write(UiaValue value, UiaVariant* into)
    {
        *into = default;
        var data = &into->_data;
        switch (value.Kind)
        {
            case UiaValue.Kinds.Integer:
                into->Type = Integer;
                *(int*)data = value.Integer;
                break;
            case UiaValue.Kinds.Boolean:
                // VARIANT_TRUE is -1, every bit set, and VARIANT_FALSE is 0.
                into->Type = Boolean;
                *(short*)data = (short)(value.IsTrue ? -1 : 0);
                break;
            case UiaValue.Kinds.Number:
                into->Type = Number;
                *(double*)data = value.Number;
                break;
            case UiaValue.Kinds.Text:
                into->Type = Text;
                *data = Marshal.StringToBSTR(value.Text ?? "");
                break;
            default:
                into->Type = Empty;
                break;
        }
    }

    /// <summary>Writes an <c>IUnknown</c> into <paramref name="into"/>, whose reference the variant now owns: UI
    /// Automation releases it with the variant (#2180).</summary>
    public static void WriteUnknown(IntPtr unknown, UiaVariant* into)
    {
        *into = default;
        into->Type = Unknown;
        into->_data = unknown;
    }

    /// <summary>Frees what the variant owns, and empties it.</summary>
    public static void Clear(UiaVariant* variant)
    {
        if (variant->Type == Text) Marshal.FreeBSTR(variant->_data);
        else if (variant->Type == Unknown && variant->_data != IntPtr.Zero) Marshal.Release(variant->_data);
        *variant = default;
    }
}
