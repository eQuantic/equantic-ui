using eQuantic.UI.Primitives;

namespace eQuantic.UI.Native.Framework;

/// <summary>What <see cref="ControlStates"/> stood at before a walk entered a control or a picture, which leaving it
/// restores.</summary>
public readonly record struct ControlScope(SimulatedState Simulated, bool InPressedControl, bool InFocusedControl,
    bool? ControlHovered, bool InControl, bool InDisabledControl, bool InPopulatedControl);
