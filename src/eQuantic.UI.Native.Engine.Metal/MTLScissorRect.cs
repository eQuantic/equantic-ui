using System.Runtime.InteropServices;

namespace eQuantic.UI.Native.Engine.Metal;

/// <summary>Metal's <c>MTLScissorRect</c>, four <c>NSUInteger</c>s in pixels of the render target, what
/// <c>setScissorRect:</c> takes by value (#2608).</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct MTLScissorRect
{
    public ulong X, Y, Width, Height;
}
