namespace eQuantic.UI.Primitives;

/// <summary>
/// Radius scale (spec §04). <see cref="Full"/> relies on the engine's CSS-rule clamp
/// (<c>RRect.Normalized()</c> caps radii at min(w,h)/2), so it is safe on any shape.
/// </summary>
public static class Radius
{
    public const float Xs = 4;    // badges, checkbox
    public const float Sm = 6;    // chips, small controls
    public const float Md = 10;   // buttons, inputs
    public const float Lg = 14;   // cards, banners
    public const float Xl = 20;   // sheets, dialogs
    public const float Full = 999; // pills, avatars, FAB (engine-clamped)
}

/// <summary>
/// The four icon sizes of Photon's design system (spec §07), which <see cref="PhotonTheme"/> states as its values and a
/// component falls back to where no theme states one. They are no limit of the vocabulary: an icon is drawn at any
/// finite size above zero, in dp, and another design language states its own (Material's 18 and 40). Icons do NOT scale
/// with Dynamic Type.
/// </summary>
public static class IconSize
{
    /// <summary>Step 1 of 4 — inline with text.</summary>
    public const float Sm = 16;
    /// <summary>Step 2 of 4 — dense UI. Sits BETWEEN <see cref="Sm"/> and <see cref="Md"/>: the
    /// name states intent, not rank, so read the ladder as Sm &lt; Dense &lt; Md &lt; Lg.</summary>
    public const float Dense = 20;
    /// <summary>Step 3 of 4 — the default.</summary>
    public const float Md = 24;
    /// <summary>Step 4 of 4 — feature-sized.</summary>
    public const float Lg = 32;

    /// <summary>
    /// Refuses what is no size (#2571): zero, a negative number, <see cref="float.NaN"/> and infinity, whose raster has
    /// no end. The one rule of an <see cref="Icon"/>, a <see cref="Spinner"/> and a box's <see cref="ContentStyle.IconSize"/>,
    /// which the runtime's twins refuse with the same exception (<c>requireIconSize</c>).
    /// </summary>
    internal static void Require(float size, string parameter)
    {
        if (!float.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(parameter, size, "An icon's size is a finite number of dp above zero.");
    }
}

/// <summary>
/// How TIGHT the controls are — a property of the TARGET, never of the call site. The same
/// <c>SizeVariant.Small</c> is 32dp under a finger and 26dp under a mouse, because a pointer is
/// precise and a fingertip is not: this is Material's density and Apple's control size, and it is
/// what keeps ONE tree honest on a phone and on a desktop. An app never asks for a smaller button
/// on the Mac; the Mac asks for a denser app.
/// </summary>
public enum Density : byte
{
    /// <summary>Touch: the §08 hit-target contract, full-size controls.</summary>
    Comfortable = 0,

    /// <summary>Pointer: chrome tightens — toolbars, sidebars, inspectors, status rails.</summary>
    Compact = 1,
}

/// <summary>
/// The CONTROL LADDER (spec A12) — height, horizontal padding, inner gap, label size, icon size,
/// corner radius and hit target for a control of a given <see cref="SizeVariant"/>.
/// <para>
/// This is a TOKEN, not a Button detail: a TextInput, Chip, Select, Stepper or SegmentedControl of
/// the same size must measure identically. Reach for it instead of re-typing 40.
/// </para>
/// </summary>
public static class Sizing
{
    public static float Height(SizeVariant size, Density density = Density.Comfortable) => size switch
    {
        SizeVariant.Small => density == Density.Compact ? 26 : 32,
        SizeVariant.Medium => density == Density.Compact ? 32 : 40,
        SizeVariant.Large => density == Density.Compact ? 40 : 48,
        SizeVariant.XLarge => density == Density.Compact ? 48 : 56,
        SizeVariant.XSmall => density == Density.Compact ? 20 : 24,
        _ => throw Unknown(size),
    };

    /// <summary>
    /// The AVATAR ladder (spec B6) — 20/24/32/40/56, deliberately NOT the control ladder: a face is
    /// a circle read at a glance, not a control you press. It lives here rather than inside the
    /// component so a caller (a gallery, a layout reserving room) reads the SAME number the
    /// component draws, instead of a copy that drifts.
    /// </summary>
    public static float Avatar(SizeVariant size) => size switch
    {
        SizeVariant.Small => 24,
        SizeVariant.Medium => 32,
        SizeVariant.Large => 40,
        SizeVariant.XLarge => 56,
        SizeVariant.XSmall => 20,
        _ => throw Unknown(size),
    };

    /// <summary>The point size of an avatar's INITIALS at each tier — the label inside the circle
    /// <see cref="Avatar"/> sizes. Here rather than in the component for the rule the rest of this
    /// class exists for: a number that moves with <see cref="SizeVariant"/> belongs to the ladder,
    /// so one place answers it and the handoff pin can hold it.</summary>
    public static float AvatarInitials(SizeVariant size) => size switch
    {
        SizeVariant.Small => 10,
        SizeVariant.Medium => 13,
        SizeVariant.Large => 16,
        SizeVariant.XLarge => 22,
        SizeVariant.XSmall => 9,
        _ => throw Unknown(size),
    };

    /// <summary>A button hugs its label and never shrinks below this (spec A12). The one control
    /// number that does NOT move with size or density, which is why it is a constant here instead
    /// of a rung — it used to be the only field of a `ButtonStyles` class whose other member was a
    /// tuple view of this ladder.</summary>
    public const float ButtonMinWidth = 64;

    // ---- the SELECTION ladder (spec B11 Checkbox, B12 Switch, B13 RadioGroup) -------------------------------------------------
    // A switch, a checkbox and a radio have no size rung of their own: there is one of each, and
    // the only thing that moves it is the DENSITY of the target. These numbers used to live in
    // three private tables inside the three components, which is why the Mac's switch stayed at
    // the size a thumb needs — a component that keeps its own copy of the ladder cannot follow it.

    /// <summary>The switch track: 52×32 under a thumb, 44×26 under a pointer.</summary>
    public static float SwitchWidth(Density density = Density.Comfortable) =>
        density == Density.Compact ? 44 : 52;

    public static float SwitchHeight(Density density = Density.Comfortable) =>
        density == Density.Compact ? 26 : 32;

    /// <summary>The travelling knob, inset <see cref="SwitchInset"/> from every edge.</summary>
    public static float SwitchThumb(Density density = Density.Comfortable) =>
        density == Density.Compact ? 20 : 26;

    public const float SwitchInset = 3;

    /// <summary>How far the knob travels — the track's slack, so it is never restated.</summary>
    public static float SwitchTravel(Density density = Density.Comfortable) =>
        SwitchWidth(density) - SwitchThumb(density) - SwitchInset * 2;

    /// <summary>The checkbox square and the radio circle — one number, both controls.</summary>
    public static float SelectionBox(Density density = Density.Comfortable) =>
        density == Density.Compact ? 20 : 22;

    /// <summary>The radio's filled centre.</summary>
    public static float RadioDot(Density density = Density.Comfortable) =>
        density == Density.Compact ? 9 : 10;

    public static float PaddingX(SizeVariant size, Density density = Density.Comfortable) => size switch
    {
        SizeVariant.Small => density == Density.Compact ? Space.S2 : Space.S3,
        SizeVariant.Medium => density == Density.Compact ? Space.S3 : Space.S4,
        SizeVariant.Large => density == Density.Compact ? Space.S4 : Space.S5,
        SizeVariant.XLarge => density == Density.Compact ? Space.S5 : Space.S6,
        SizeVariant.XSmall => density == Density.Compact ? 6 : Space.S2,
        _ => throw Unknown(size),
    };

    /// <summary>Gap between a control's icon and its label.</summary>
    public static float Gap(SizeVariant size) => size switch
    {
        SizeVariant.Small => 6,
        SizeVariant.Medium => Space.S2,
        SizeVariant.Large => Space.S2,
        SizeVariant.XLarge => 10,
        SizeVariant.XSmall => Space.S1,
        _ => throw Unknown(size),
    };

    public static float LabelSize(SizeVariant size, Density density = Density.Comfortable) => size switch
    {
        SizeVariant.Small => density == Density.Compact ? 11.5f : 13,
        SizeVariant.Medium => density == Density.Compact ? 13 : 15,
        SizeVariant.Large => density == Density.Compact ? 14.5f : 16,
        SizeVariant.XLarge => density == Density.Compact ? 15.5f : 17,
        SizeVariant.XSmall => density == Density.Compact ? 11 : 12,
        _ => throw Unknown(size),
    };

    public static float Icon(SizeVariant size) => size switch
    {
        SizeVariant.Small => IconSize.Sm,
        SizeVariant.Medium => IconSize.Dense,
        SizeVariant.Large => IconSize.Dense,
        SizeVariant.XLarge => IconSize.Md,
        SizeVariant.XSmall => IconSize.Sm,
        _ => throw Unknown(size),
    };

    public static float Radius(SizeVariant size) => size switch
    {
        SizeVariant.Small => Primitives.Radius.Md,
        SizeVariant.Medium => Primitives.Radius.Md,
        SizeVariant.Large => Primitives.Radius.Md,
        SizeVariant.XLarge => Primitives.Radius.Lg,
        // A box 24 high takes the scale's small step: 10 on it is nearly a pill.
        SizeVariant.XSmall => Primitives.Radius.Sm,
        _ => throw Unknown(size),
    };
    /// <summary>The hit rect: a finger's §08 minimum, except XLarge whose visual already exceeds it,
    /// and a pointer's visual bounds, never less than <see cref="Touch.MinPointerTarget"/>.</summary>
    public static float HitTarget(SizeVariant size, Density density = Density.Comfortable)
    {
        // A POINTER lands where it is aimed, so a dense control needs no invisible margin around it
        // (on a toolbar of 26dp buttons those margins would overlap each other), only the floor.
        // A finger gets the §08 minimum, always.
        var height = Height(size, density);
        if (density == Density.Compact) return MathF.Max(height, Touch.MinPointerTarget);
        return size == SizeVariant.XLarge ? 56 : Touch.MinTarget;
    }

    /// <summary>The refusal every lookup by size makes of a value outside the enum: a discard arm that answered a rung
    /// would draw a size nobody named, in silence (#2570).</summary>
    private static ArgumentOutOfRangeException Unknown(SizeVariant size) =>
        new(nameof(size), size, "A size the control ladder has no rung for.");
}

/// <summary>Touch-target rules (spec §08): the engine enforces the stricter 48dp on both platforms.</summary>
public static class Touch
{
    /// <summary>Minimum hit-rect side under a FINGER; visuals may be smaller, the framework expands the slop symmetrically.</summary>
    public const float MinTarget = 48;

    /// <summary>
    /// Minimum hit-rect side under a POINTER (<see cref="Density.Compact"/>), the minimum WCAG 2.2
    /// SC 2.5.8 asks of a target: the visual bounds, grown symmetrically to this. A pointer lands
    /// where it is aimed, so a dense toolbar's 26dp buttons grow nothing, and a 20dp checkbox is no
    /// longer a 20dp target (#430).
    /// </summary>
    public const float MinPointerTarget = 24;

    /// <summary>Drag beyond this distance from the hit rect cancels a press without firing.</summary>
    public const float PressCancelSlop = 12;

    /// <summary>
    /// How far one LINE of wheel scrolling travels. A trackpad reports its scroll in points and
    /// needs no conversion; a mouse wheel reports LINES, and taking that number for points makes a
    /// notch move three pixels — the whole page then costs a hundred turns of the wheel. Sixteen is
    /// the browsers' own line, so a wheel behaves the same in a Photon window as in a page.
    /// </summary>
    public const float WheelLine = 16;

    /// <summary>
    /// How long a trackpad's gesture goes on with nothing coming of it, where the platform does not say when the fingers
    /// lift (#1662): a browser, and Windows before 11 24H2. Longer than the gap between two events of a slow swipe, and
    /// short enough that a gesture made after another is one of its own.
    /// </summary>
    public const int PanZoomQuietMs = 150;

    /// <summary>
    /// How far a wheel event moves the content, in dp. A trackpad reports PRECISE deltas already in
    /// points and passes straight through; a wheel reports LINES, and each is
    /// <see cref="WheelLine"/>. Taking a line count for points is why a page moved a few pixels per
    /// notch — the rule lives here, where it can be stated and tested, rather than inside a shell's
    /// event interop where nobody can see it.
    /// </summary>
    [ServerOnly]
    public static float WheelTravel(float delta, bool precise) =>
        precise ? delta : delta * WheelLine;
}

/// <summary>Easing curves (spec §06): cubic-bézier control points and nothing else. The spring is a
/// separate type, <see cref="SpringSpec"/>, which nothing consumes yet.
/// <para>
/// The browser holds a curve as the record's data, <c>{ x1, y1, x2, y2 }</c>, wherever it meets one:
/// a preset, a motion role's curve, a transition's easing, a curve a component makes. Until #518 the
/// design system exported a preset as an array and the runtime's motion role declared a preset name,
/// so a component that read a point read undefined, and one that made a curve threw.
/// </para></summary>
[TwinIsData("The browser makes a curve as { x1, y1, x2, y2 } in the generated design system's presets and motion roles, in the runtime's transition default and in a hydration payload, and none of them constructs one.")]
public readonly record struct Curve(float X1, float Y1, float X2, float Y2)
{
    /// <summary>On-screen moves: tab indicator, segmented thumb, reorder.</summary>
    public static readonly Curve Standard = new(0.2f, 0f, 0f, 1f);
    /// <summary>Entrances: sheets up, toasts in, page push.</summary>
    public static readonly Curve Decelerate = new(0f, 0f, 0f, 1f);
    /// <summary>Exits (paired with ⅔ of the enter duration).</summary>
    public static readonly Curve Accelerate = new(0.3f, 0f, 1f, 1f);
    /// <summary>A constant rate: what a loop that never settles moves on.</summary>
    public static readonly Curve Linear = new(0f, 0f, 1f, 1f);
}

/// <summary>Spring parameters meant for gesture releases (sheet snap, swipe settle). Shipped as a TYPE
/// only: nothing consumes it yet, and releases glide to their target over <see cref="Motion.BaseMs"/>
/// with smoothstep (Native.Framework, DragClock). docs/design/status.json tracks the behaviour as a
/// request, and HandoffStatusTests fails the day something outside this file starts reading it.</summary>
public readonly record struct SpringSpec(float Stiffness, float Damping, float Mass)
{
    public static readonly SpringSpec Default = new(380, 34, 1);
}

/// <summary>Motion durations (spec §06) — animate transform &amp; opacity only.</summary>
public static class Motion
{
    /// <summary>Pressed feedback and hover-like states.</summary>
    public const int FastMs = 100;
    /// <summary>Most state changes.</summary>
    public const int BaseMs = 200;
    /// <summary>Surface enter/exit.</summary>
    public const int SlowMs = 300;
    /// <summary>Reduce Motion accessibility setting replaces ALL movement with a crossfade of this length.</summary>
    public const int ReducedCrossfadeMs = 120;

    /// <summary>Exit duration rule: ⅔ of the paired enter duration (with <see cref="Curve.Accelerate"/>).</summary>
    public static int ExitFor(int enterMs) => enterMs * 2 / 3;

    // ---- Named roles ---------------------------------------------------------------------------
    // A duration alone still leaves the curve to guesswork, and every call site that has to decide
    // invents a number off the scale. Reach for the ROLE and both come with it.

    /// <summary>Pressed and hover-like feedback — the fastest thing a user can perceive as response.</summary>
    public static readonly MotionSpec Press = new(FastMs, Curve.Standard);

    /// <summary>A state change on something already on screen: selection, tint, enable/disable.</summary>
    public static readonly MotionSpec State = new(BaseMs, Curve.Standard);

    /// <summary>A surface arriving — sheet, toast, popover, page push.</summary>
    public static readonly MotionSpec Enter = new(SlowMs, Curve.Decelerate);

    /// <summary>The paired exit: ⅔ of the enter, accelerating out.</summary>
    public static readonly MotionSpec Exit = new(ExitFor(SlowMs), Curve.Accelerate);

    /// <summary>An element flying between two places. What a theme states in its own
    /// <see cref="IAppTheme.MotionRoles"/> comes first.</summary>
    public static readonly MotionSpec Flight = new(SlowMs, Curve.Standard);
}

/// <summary>
/// A motion ROLE — a duration and the curve that belongs with it, so a call site names what is
/// happening instead of picking a number. The settle after a gesture is NOT here: releases glide to
/// their target over <see cref="Motion.BaseMs"/> (DragClock), and the velocity-taking spring is still a
/// request.
/// </summary>
public readonly record struct MotionSpec(int DurationMs, Curve Curve);
