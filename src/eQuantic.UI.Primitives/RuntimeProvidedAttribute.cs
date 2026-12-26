namespace eQuantic.UI.Primitives;

/// <summary>
/// Marks a type the BROWSER RUNTIME provides (an export of <c>@equantic/runtime</c>): eqc imports it
/// from the runtime package instead of emitting/expecting a per-app module. Types in the
/// <c>eQuantic.UI.Primitives</c> namespace get this routing implicitly (the shared vocabulary);
/// the attribute extends it to runtime-backed types living elsewhere — e.g. the web adapter
/// <c>VisualNodeComponent</c>. A static helper carrying this attribute is not emitted as a per-app
/// module because its implementation already comes from the runtime package. The TS export must carry the SAME name.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Interface, Inherited = false)]
public sealed class RuntimeProvidedAttribute : Attribute
{
    /// <summary>
    /// Whether the runtime has the type's SHAPE alone: it declares the interface its values are read by, and exports
    /// nothing of the name, so no module may write it as a value. A value of such a type is a plain object, built as
    /// one and handed over by the server as one (<c>HtmlNode</c>, the object the reconciler reads).
    /// </summary>
    public bool IsShape { get; init; }
}
