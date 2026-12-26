namespace eQuantic.UI.Native.Engine.Metal;

/// <summary>
/// One Metal render pass as an <see cref="IRhiCommandList"/>: pipeline selection resolves against
/// the pass target's pixel format through the device's fixed registry, uniforms travel inline via
/// <c>setFragmentBytes</c> (160 bytes — comfortably under Metal's 4 KB inline limit), and every
/// draw is the fullscreen triangle. Submitting a drawable pass presents on commit.
/// </summary>
internal sealed class MetalCommandList : IRhiCommandList
{
    private const ulong PrimitiveTypeTriangle = 3;

    private readonly MetalDevice _device;
    private readonly IntPtr _commandBuffer;
    private readonly IntPtr _encoder;
    private readonly ulong _pixelFormat;
    private readonly IntPtr _drawable;
    private RhiScissor? _scissor;
    private bool _ended;

    internal MetalCommandList(MetalDevice device, IntPtr commandBuffer, IntPtr encoder, ulong pixelFormat, IntPtr drawable)
    {
        _device = device;
        _commandBuffer = commandBuffer;
        _encoder = encoder;
        _pixelFormat = pixelFormat;
        _drawable = drawable;
    }

    public void SetPipeline(RhiPipelineKind kind) =>
        ObjC.SendVoid(_encoder, Sel("setRenderPipelineState:"), _device.PipelineState(_pixelFormat, kind));

    public void BindTexture(int slot, IRhiTexture texture, RhiFilter filter = RhiFilter.Nearest)
    {
        ObjC.SendVoid(_encoder, Sel("setFragmentTexture:atIndex:"), ((IMetalBindable)texture).Texture, (ulong)slot);
        // ONE sampler slot serves every entry point (the shader declares a single SamplerState);
        // the filtered paths read through it, the Load paths never notice.
        ObjC.SendVoid(_encoder, Sel("setFragmentSamplerState:atIndex:"), _device.Sampler(filter), 0ul);
    }

    public void Draw(in DrawUniforms uniforms, in RhiScissor scissor)
    {
        SetScissor(in scissor);
        unsafe
        {
            fixed (DrawUniforms* bytes = &uniforms)
            {
                ObjC.SendVoid(_encoder, Sel("setFragmentBytes:length:atIndex:"),
                    (IntPtr)bytes, (ulong)sizeof(DrawUniforms), 0);
            }
        }
        ObjC.SendVoid(_encoder, Sel("drawPrimitives:vertexStart:vertexCount:"), PrimitiveTypeTriangle, 0, 3);
    }

    /// <summary>Bounds the draws that follow to <paramref name="scissor"/>, a rectangle of the target (#2608). An
    /// encoder's scissor holds until it is set again, so it is set only when it moves. The first draw sets it, and every
    /// one after reads it, whatever the pass began with.</summary>
    private void SetScissor(in RhiScissor scissor)
    {
        if (_scissor == scissor) return;
        _scissor = scissor;
        ObjC.SendVoid(_encoder, Sel("setScissorRect:"), new MTLScissorRect
        {
            X = (ulong)scissor.X, Y = (ulong)scissor.Y, Width = (ulong)scissor.Width, Height = (ulong)scissor.Height,
        });
    }

    public void Submit(bool waitUntilCompleted)
    {
        _ended = true;
        ObjC.SendVoid(_encoder, Sel("endEncoding"));

        // A DRAWABLE is presented inside the caller's CATransaction, not queued on the command
        // buffer. Queued, the layer's new BOUNDS land in one transaction and the matching pixels in
        // another — and in between the compositor stretches the old frame to the new size, which is
        // what a live resize looked like all the way until the button came up. Scheduling first and
        // presenting here puts both in the same transaction: the frame and the size change together.
        // (The layer must carry presentsWithTransaction; the window shell sets it.)
        if (_drawable != IntPtr.Zero)
        {
            ObjC.SendVoid(_commandBuffer, Sel("commit"));
            ObjC.SendVoid(_commandBuffer, Sel("waitUntilScheduled"));
            ObjC.SendVoid(_drawable, Sel("present"));
            if (waitUntilCompleted) ObjC.SendVoid(_commandBuffer, Sel("waitUntilCompleted"));
            return;
        }

        ObjC.SendVoid(_commandBuffer, Sel("commit"));
        if (waitUntilCompleted)
            ObjC.SendVoid(_commandBuffer, Sel("waitUntilCompleted"));
    }

    /// <summary>
    /// A pass never submitted is abandoned: its encoder is ended and its command buffer is never committed, so
    /// nothing it recorded runs and its drawable is not presented. An encoder released unended aborts the process
    /// ("Command encoder released without endEncoding"), which is what a frame that threw mid-pass did (#2139).
    /// </summary>
    public void Dispose()
    {
        if (_ended) return;
        _ended = true;
        ObjC.SendVoid(_encoder, Sel("endEncoding"));
    }

    private static IntPtr Sel(string name) => ObjC.sel_registerName(name);
}
