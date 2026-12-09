namespace eQuantic.UI.Native.Shell.Windows.Accessibility;

/// <summary>A property of an element whose answer changed with a frame, which a reader is told of with
/// <c>UiaRaiseAutomationPropertyChangedEvent</c>.</summary>
internal readonly record struct UiaChange(UiaElement Element, UiaProperty Property, UiaValue Old, UiaValue New);
