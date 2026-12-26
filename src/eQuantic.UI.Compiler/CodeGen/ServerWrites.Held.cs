using eQuantic.UI.Compiler.CodeGen;

namespace eQuantic.UI;

/// <summary>What the server's code does to the objects the component's members hold, which eqc alone asks.</summary>
internal sealed partial class ServerWrites
{
    /// <summary>What the code that was read does to those objects.</summary>
    public IReadOnlyList<HeldWork> Work => _writes.Work;

    /// <summary>Whether the component is handed on to code that was not read, which may do anything to what it holds.</summary>
    public bool MayWriteAny => _writes.MayWriteAny;
}
