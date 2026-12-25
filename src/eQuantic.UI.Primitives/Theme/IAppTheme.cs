namespace eQuantic.UI.Primitives;

/// <summary>
/// The theme every target draws with (spec §09): the web writes it into the page's stylesheet, Photon
/// resolves it once per build pass into plain structs on the primitive tree (zero allocation in
/// steady state, plan D9), and an email inlines it. Every colour is a light/dark
/// <see cref="ColorToken"/>. It says the document as well as the components (the surface, the text,
/// the faces, the selection, the placeholder and the scrollbars), so an app writes no CSS for any of
/// them.
/// </summary>
[NotAService]
public interface IAppTheme
{
    // Surfaces & structure
    ColorToken Background { get; }
    ColorToken Surface { get; }
    ColorToken SurfaceSubtle { get; }
    /// <summary>The moving glint of the Skeleton shimmer (spec B16) — translucent white over
    /// SurfaceSubtle in both modes; decorative, no contrast requirement.</summary>
    ColorToken SurfaceHighlight { get; }
    ColorToken Border { get; }
    ColorToken BorderStrong { get; }

    // Text tiers
    ColorToken TextPrimary { get; }
    ColorToken TextSecondary { get; }
    ColorToken TextMuted { get; }
    ColorToken TextInverse { get; }

    // Interaction chrome
    ColorToken FocusRing { get; }
    ColorToken LinkColor { get; }
    ColorToken Scrim { get; }

    // The document's chrome: what a page or a window draws around the components. Each defaults to
    // the value the SDK drew with before it was the theme's, so a theme that sets none draws as it did.

    /// <summary>
    /// The wash behind selected text: the document's selection on the web, and the code editor's on
    /// every target. Defaults to <see cref="FocusRing"/> at 28%, translucent so the text keeps its
    /// colour through it.
    /// </summary>
    ColorToken Selection => FocusRing.WithOpacity(0.28f);

    /// <summary>
    /// The colour selected text takes, or null for its own. A theme whose <see cref="Selection"/> is
    /// opaque names one, so the selected text stays readable on it.
    /// </summary>
    ColorToken? OnSelection => null;

    /// <summary>The placeholder an empty field shows. Defaults to <see cref="TextMuted"/>.</summary>
    ColorToken Placeholder => TextMuted;

    /// <summary>
    /// A scrollbar's thumb: the page's on the web, and a table's on every target. Defaults to
    /// <see cref="TextMuted"/> at 55%.
    /// </summary>
    ColorToken ScrollbarThumb => TextMuted.WithOpacity(0.55f);

    /// <summary>A scrollbar's track. Defaults to <see cref="SurfaceSubtle"/>.</summary>
    ColorToken ScrollbarTrack => SurfaceSubtle;

    /// <summary>
    /// The five sub-tokens for a variant. Filled variants come from the palette; Outline / Ghost / Link
    /// are DERIVED (spec §01): transparent fill + Text/Border tokens, pressed = SurfaceSubtle
    /// (Link: pressed swaps the TEXT to Primary.Pressed — fill stays transparent).
    /// </summary>
    VariantColors Colors(Variant variant);

    /// <summary>The type scale row for a role (spec §02).</summary>
    TypeStyle Type(TypeRole role);

    /// <summary>
    /// The face this theme sets CODE in, or null for the platform's own fixed-pitch face.
    ///
    /// <para>
    /// A second family, and it has to be second rather than a role: <c>TypeStyle.Family</c> is
    /// themeable per ROLE, and <c>Mono</c> is a per-NODE property — a branch name is monospaced and
    /// the word beside it is not, both <c>TypeRole.Caption</c> — so the two never meet. No role in
    /// any shipped scale sets <c>Mono</c>, which makes a <c>style.Mono ? code : text</c> branch
    /// inside <see cref="Type"/> dead code rather than the answer. Reported by the eQuantic Code
    /// IDE, whose handoff names one proportional face and one code face, and whose theme could
    /// carry exactly one of them.
    /// </para>
    ///
    /// <para>
    /// Without this a brand code face has to be named at every call site, which is the work a theme
    /// exists to remove.
    /// </para>
    /// <para>
    /// A family with files ships them: the web serves and declares them, and Photon registers them
    /// (<see cref="FontFamily"/>).
    /// </para>
    /// </summary>
    FontFamily? MonoFamily => null;

    /// <summary>
    /// The face this theme sets TEXT in, or null for the platform's own: the face of every text whose
    /// role and call site name none, and the document's face on the web. The proportional twin of
    /// <see cref="MonoFamily"/>, resolved by the same merge (<c>EffectiveTypeStyle.WithThemeFace</c>).
    /// <para>
    /// A family with files ships them: the web serves and declares them, preloading the upright ones,
    /// and Photon registers them with its text engine (<see cref="FontFamily"/>). A family with none is
    /// the platform's: one the machine does not have falls back on the web, and Photon reports it
    /// unresolved, as it does for a role's face.
    /// </para>
    /// </summary>
    FontFamily? TextFamily => null;

    /// <summary>Elevation level 0–5 (spec §05). Level 0 is none (+1dp Border); dark E1–E2 ALSO require a 1dp border.</summary>
    ShadowSpec Elevation(int level);

    /// <summary>The corner radius (dp) for a shape role — SHAPE is theme-driven (M3 customizes it).</summary>
    float Shape(ShapeScale scale);

    /// <summary>Disabled is not a color pair: a 38% opacity group over the resolved style (spec §01).</summary>
    float DisabledOpacity { get; }

    /// <summary>
    /// The colours a chart draws DATA with — identity, magnitude, polarity and state — as distinct
    /// from the colours the interface is drawn with. DEFAULTED to the validated reference instance
    /// (<see cref="DataPalette.Default"/>) so a theme that never thought about charts still serves
    /// one correctly; a theme with brand ramps overrides this and nothing else. The SDK's tests
    /// audit the DEFAULT (<c>DataPaletteTests</c>); an override is the theme's own and nothing checks
    /// it at run time, so eight hues in a fixed order that clear the colour-vision gates is the
    /// contract it takes on.
    /// </summary>
    DataPalette Data => DataPalette.Default;

    /// <summary>
    /// The spreadsheet's slot (<see cref="SheetTheme"/>), the first of the per-component slots of
    /// <c>docs/ELEMENT-TREE-PLAN.md</c> §3.10 and in their shape: NULL by default, which the spreadsheet
    /// reads as its own colours derived from this theme's foundation, so every theme an app wrote keeps
    /// compiling and draws a sheet correctly. A theme that wants its grid in its own colours answers a
    /// slot naming only those; it crosses to the browser in the theme's JSON as <see cref="Data"/> does.
    /// </summary>
    SheetTheme? Sheet => null;

    /// <summary>
    /// The values this theme carries beyond the members every theme answers (<see cref="ThemeValues"/>):
    /// records of its design language's own, such as Material's named colour roles, or of the app's, such as
    /// its brand's inks and type styles, one of each type. <see cref="ThemeValues.None"/> by default, so every
    /// theme an app wrote keeps compiling and drawing as it did. A component reads one with
    /// <c>context.Theme.Value&lt;T&gt;()</c> (<see cref="AppThemeExtensions.Value{T}"/>), and a subtree lays
    /// its own over it with <c>theme.With(values: [...])</c>.
    /// <para>
    /// A record holds data only: colours as <see cref="ColorToken"/>, type styles, families, distances,
    /// insets, shadows, motion, numbers, flags, strings, enums, and lists and records of them. It crosses to
    /// the browser with the theme, and a colour of it follows the modes and the contrast level on every
    /// target, as a colour of the theme's own members does. A delegate or a node has no form there.
    /// </para>
    /// </summary>
    ThemeValues Values => ThemeValues.None;

    /// <summary>
    /// The control ladder every sized control reads (<see cref="ControlsTheme"/>), NULL by default, which
    /// a control reads as <see cref="Sizing"/>. A theme that changes how tall a medium control is answers
    /// a slot naming that rung, and every medium control follows (<c>docs/ELEMENT-TREE-PLAN.md</c> §3.10).
    /// </summary>
    ControlsTheme? Controls => null;

    /// <summary>
    /// The Button's slot (<see cref="ButtonTheme"/>), NULL by default, which a button reads as its own
    /// defaults: the ladder through <see cref="Controls"/>, and its constants.
    /// </summary>
    ButtonTheme? Button => null;

    /// <summary>The slot of the Dialog, the BottomSheet and the Drawer (<see cref="ModalTheme"/>), NULL by default, which each reads as its own
    /// defaults. Plural, since <see cref="Surface"/> is the colour they are filled with.</summary>
    ModalTheme? Modal => null;

    /// <summary>The slot of the Popover, the Menu and the Tooltip (<see cref="MenuTheme"/>), NULL by default, which each reads as its own
    /// defaults.</summary>
    MenuTheme? Menu => null;

    /// <summary>The slot of the Toast, the Banner and the CookieConsent (<see cref="NoticeTheme"/>), NULL by default, which each reads as its own
    /// defaults.</summary>
    NoticeTheme? Notice => null;

    /// <summary>The slot of the ProgressBar, the PullToRefresh and the Skeleton (<see cref="ProgressTheme"/>), NULL by default, which each reads as its own
    /// defaults.</summary>
    ProgressTheme? Progress => null;

    /// <summary>The slot of the Card (<see cref="CardTheme"/>), NULL by default, which each reads as its own
    /// defaults.</summary>
    CardTheme? Card => null;

    /// <summary>
    /// The navigation family's slot (<see cref="NavigationTheme"/>): Tabs, BottomNavigation, NavigationRail,
    /// AppBar, Breadcrumb, Pagination and PageIndicator, NULL by default, which each reads as its own
    /// defaults.
    /// </summary>
    NavigationTheme? Navigation => null;

    /// <summary>
    /// The list family's slot (<see cref="ListTheme"/>): ListItem, List, Divider, Accordion and
    /// SwipeableRow, NULL by default, which each reads as its own defaults.
    /// </summary>
    ListTheme? List => null;

    /// <summary>
    /// The table family's slot (<see cref="TableTheme"/>): Table and DataTable, NULL by default, which each
    /// reads as its own defaults.
    /// </summary>
    TableTheme? Table => null;

    /// <summary>
    /// The badge family's slot (<see cref="BadgeTheme"/>): Badge, Avatar and EmptyState, NULL by default,
    /// which each reads as its own defaults.
    /// </summary>
    BadgeTheme? Badge => null;

    /// <summary>
    /// The calendar family's slot (<see cref="CalendarTheme"/>): Calendar and DatePicker, NULL by default,
    /// which each reads as its own defaults.
    /// </summary>
    CalendarTheme? Calendar => null;

    /// <summary>
    /// The rendered document's slot (<see cref="MarkdownTheme"/>), NULL by default, which a Markdown reads
    /// as its own defaults. A Markdown's own <c>Style</c> comes first, member by member, as a code
    /// decoration's colour comes before its kind's.
    /// </summary>
    MarkdownTheme? Markdown => null;

    /// <summary>
    /// The look of an item carried in a sortable list (<see cref="SortableTheme"/>), NULL by default, which reads as
    /// <see cref="SortPlacement"/>'s defaults. A list's own <see cref="Primitives.Sortable.Style"/> comes first,
    /// member by member (#1602).
    /// </summary>
    SortableTheme? Sortable => null;

    /// <summary>
    /// What the spacing steps mean in this theme, in dp (<see cref="SpaceScale"/>): the grid every gap, padding, inset
    /// and offset written with a <see cref="Space"/> step is drawn on. The 4dp grid by default, so a theme that states
    /// nothing draws as it always did; a design on another grid states it once, and a <see cref="Theme"/> over part
    /// of a screen can give that part another. Not a method named <c>Space</c>, which would hide the type inside
    /// every theme.
    /// </summary>
    SpaceScale Spacing => SpaceScale.Default;

    /// <summary>
    /// How this theme times the movements it has a role for (<see cref="Primitives.MotionRoles"/>). The design system's
    /// own by default, so a theme that states nothing moves as it always did, and a design language with durations of its
    /// own states them once. Not a member named <c>Motion</c>, which would hide the type inside every theme.
    /// </summary>
    MotionRoles MotionRoles => MotionRoles.Default;

    /// <summary>
    /// The colour of a code token. DEFAULTED from the palette the theme already has — a design
    /// system that ships one set of variants should not have to invent a second one to show code,
    /// and a theme that wants a real syntax palette overrides this and nothing else.
    /// <para>
    /// The mapping is chosen for READING, not for decoration: comments recede to the muted tier,
    /// strings and numbers take the two calm variants (success, warning), keywords take the primary
    /// accent, and the punctuation that only separates stays quieter than the code it separates.
    /// </para>
    /// </summary>
    ColorToken Code(CodeTokenKind kind) => kind switch
    {
        CodeTokenKind.Keyword => Colors(Variant.Primary).Base,
        CodeTokenKind.Type => Colors(Variant.Info).Base,
        CodeTokenKind.String => Colors(Variant.Success).Base,
        CodeTokenKind.Number => Colors(Variant.Warning).Base,
        CodeTokenKind.Comment => TextMuted,
        CodeTokenKind.Function => Colors(Variant.Tertiary).Base,
        CodeTokenKind.Attribute => Colors(Variant.Warning).OnSubtle,
        CodeTokenKind.Property => Colors(Variant.Info).OnSubtle,
        CodeTokenKind.Constant => Colors(Variant.Destructive).Base,
        CodeTokenKind.Operator => TextSecondary,
        CodeTokenKind.Punctuation => TextSecondary,
        _ => TextPrimary,
    };

    /// <summary>
    /// The IconButton's slot (<see cref="IconButtonTheme"/>), NULL by default, which an icon button reads
    /// as its own defaults: the side through <see cref="Controls"/>, and its constants.
    /// </summary>
    IconButtonTheme? IconButton => null;

    /// <summary>
    /// The fields' slot (<see cref="InputTheme"/>): TextInput, SearchField, Select and TimePicker, NULL by
    /// default, which each reads as its own defaults.
    /// </summary>
    InputTheme? Input => null;

    /// <summary>
    /// The selection controls' slot (<see cref="SelectionControlsTheme"/>): Checkbox, RadioGroup, Switch and
    /// Slider, NULL by default, which each reads as its own defaults.
    /// </summary>
    SelectionControlsTheme? SelectionControls => null;

    /// <summary>
    /// The segmented controls' slot (<see cref="SegmentedTheme"/>): SegmentedControl and Stepper, NULL by
    /// default, which each reads as its own defaults.
    /// </summary>
    SegmentedTheme? Segmented => null;

    /// <summary>
    /// The Chip's slot (<see cref="ChipTheme"/>), NULL by default, which a chip reads as its own defaults.
    /// </summary>
    ChipTheme? Chip => null;
}
