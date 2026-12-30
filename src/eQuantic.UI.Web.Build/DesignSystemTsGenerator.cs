using System.Globalization;
using System.Reflection;
using System.Text.Json;
using eQuantic.UI.Codegen;
using eQuantic.UI.Components;
using eQuantic.UI.Primitives;
using eQuantic.UI.Web;

namespace eQuantic.UI.Web.Build;

/// <summary>
/// Generates the TypeScript design-system module the browser runtime ships
/// (<c>src/shared/design-system.generated.ts</c>): spacing/radius/icon/touch/motion scales, the
/// Button size table, and the full <c>PhotonTheme</c> — every value read from the C# single source
/// (reflection over the token classes, real calls into <see cref="PhotonTheme.Instance"/> and
/// <see cref="Sizing"/>). Hand-writing these values client-side is forbidden by the
/// same rule that governs the generated CSS; a parity test regenerates and byte-compares the
/// committed file (<c>EQ_UPDATE_DESIGN_TS=1</c> to refresh it).
/// </summary>
public static class DesignSystemTsGenerator
{
    /// <summary>The curves and the durations (<c>src/shared/motion.generated.ts</c>), which import nothing that imports a
    /// theme: a transition is built from them, and the design system builds transitions while it loads, for the recipes it
    /// ships.</summary>
    public static string GenerateMotion()
    {
        var ts = new CodeWriter();
        AppendHeader(ts);
        ts.AppendLine("import type { CurveValue } from './nodes';");
        ts.AppendLine("import { MotionSpec } from './primitive-values';");
        AppendCurves(ts);
        AppendConstScale(ts, typeof(Motion), "Motion");
        return ts.ToString();
    }

    private static void AppendHeader(CodeWriter ts)
    {
        ts.AppendLine("/**");
        ts.AppendLine(" * GENERATED — do not edit. Every value comes from the C# design-system single source");
        ts.AppendLine(" * (eQuantic.UI.Primitives). Regenerate: EQ_UPDATE_DESIGN_TS=1 dotnet test eQuantic.UI.Web.Tests");
        ts.AppendLine(" * (DesignSystemTsGeneratorTests pins this file byte-for-byte against the generator).");
        ts.AppendLine(" */");
        ts.AppendLine();
    }

    public static string Generate(IAppTheme theme)
    {
        var ts = new CodeWriter();
        AppendHeader(ts);
        // A face is a family with the files it ships, as the theme bridge sends it (ThemeBridge.Family),
        // so the client's two producers of a theme agree. Imported only when the theme names one, which
        // Photon's does not.
        // Decided by the rule that decides whether each is written, so nothing is imported unused.
        var written = new[] { theme.MonoFamily, theme.TextFamily }
            .Where(face => face is { Name.Length: > 0 } && FaceName.IsWellFormed(face.Name)).ToList();
        var named = written.Count > 0;
        var shipped = written.Any(face => face!.Files.Count > 0);
        var stops = Enum.GetValues<TypeRole>().Any(role => theme.Type(role).Scaling.Kind == TypeScalingKind.Stops);
        ts.AppendLine($"import {{ ColorToken, {(named ? "FontFamily, " : "")}{(shipped ? "FontFile, " : "")}ShadowSpec, SpaceScale, ThemeValues, TypeScaling, {(stops ? "TypeStop, " : "")}TypeStyle, VariantColors, codeTokenColor }} from './value-types';");
        ts.AppendLine("import type { AppTheme } from './value-types';");
        ts.AppendLine("import type { ColorValue } from './nodes';");
        ts.AppendLine("import { DataPalette, DivergingScale, StatusScale } from './data-palette';");
        ts.AppendLine("import { Motion } from './motion.generated';");
        ts.AppendLine("import type { MotionSpec } from './primitive-values';");
        ts.AppendLine("import { hashesByValue } from '../utils/hash';");
        // Each slot the theme fills is built by its family's builder, named for its record
        // (`ControlsTheme` → `controlsTheme`), from the JSON the bridge writes; imported only when used.
        // A record that states a fallback of its own (`ButtonTheme.Default`) is written below, whichever slots this theme fills.
        var fallbacks = ThemeBridge.Defaults().Select(fallback => fallback.GetType()).ToList();
        var builders = ThemeBridge.Slots(theme).Select(slot => Camel(slot.Slot.GetType().Name))
            .Concat(fallbacks.Select(record => Camel(record.Name))).Distinct().ToList();
        ts.AppendLine("import { refusedValue } from '../utils/guards';");
        var imports = builders.Concat(fallbacks.Select(record => record.Name)).ToList();
        if (imports.Count > 0)
            ts.AppendLine($"import {{ {string.Join(", ", imports.Order(StringComparer.Ordinal))} }} from './theme-slots';");
        ts.AppendLine();
        ts.AppendLine("const c = (r: number, g: number, b: number, a: number): ColorValue => ({ r, g, b, a });");
        ts.AppendLine("const t = (light: ColorValue, dark: ColorValue): ColorToken => new ColorToken(light, dark);");

        AppendConstScale(ts, typeof(Space), "Space");
        AppendConstScale(ts, typeof(Radius), "Radius");
        AppendConstScale(ts, typeof(IconSize), "IconSize");
        AppendConstScale(ts, typeof(Touch), "Touch");
        ts.AppendLine();
        ts.AppendLine("export { Curve, Motion } from './motion.generated';");
        AppendMotionRoles(ts);

        AppendSizing(ts);
        AppendVariantColors(ts, theme);
        AppendTypeScale(ts, theme);
        AppendElevations(ts, theme);
        AppendShape(ts, theme);
        AppendTheme(ts, theme);

        return ts.ToString();
    }

    /// <summary>
    /// The spec §06 easing curves, each as the record's DATA, <c>{ x1, y1, x2, y2 }</c>: the one shape
    /// a curve has in the browser (<c>[TwinIsData]</c>), which a component reads as C# does
    /// (<c>Curve.Standard.X1</c>) and the lowering writes as <c>cubic-bezier()</c>. A preset was an
    /// array until #518, so a component that read a point read undefined.
    /// <para>
    /// Each point is the SINGLE the record holds, written as the double it is, as eqc writes a float
    /// constant (<c>ConstantLiteral</c>): <c>0.2f</c> is <c>0.20000000298023224</c>, and the
    /// shortest text, <c>0.2</c>, names another number in JavaScript, so a preset would not equal
    /// the same curve a component makes. The CSS reads the same either way: its number is rounded to
    /// four places on both sides (<c>TokenCss.Number</c>).
    /// </para>
    /// </summary>
    private static void AppendCurves(CodeWriter ts)
    {
        ts.AppendLine();
        ts.AppendLine("export const Curve = {");
        foreach (var field in typeof(Curve).GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => f.FieldType == typeof(Curve)))
        {
            var curve = (Curve)field.GetValue(null)!;
            ts.AppendLine($"  {Camel(field.Name)}: {{ x1: {Single(curve.X1)}, y1: {Single(curve.Y1)}, "
                + $"x2: {Single(curve.X2)}, y2: {Single(curve.Y2)} }},");
        }
        ts.AppendLine("} as const;");
        // The record's own name is also its TYPE in a twin the transpiler writes (`CurveEvaluator.Ease(Curve curve, …)`),
        // so the name carries both meanings, as a class does: the presets above and the shape a curve is.
        ts.AppendLine("export type Curve = CurveValue;");
    }

    /// <summary>A static token class of numeric consts (Space, Radius, …) → a const object of camelCase members.</summary>
    private static void AppendConstScale(CodeWriter ts, Type scale, string exportName)
    {
        ts.AppendLine();
        ts.AppendLine($"export const {exportName} = {{");
        foreach (var field in scale.GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => f.IsLiteral))
        {
            var value = System.Convert.ToSingle(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
            ts.AppendLine($"  {Camel(field.Name)}: {Num(value)},");
        }

        // NAMED roles (Motion.Press, Motion.Enter, …) are `static readonly MotionSpec`, not consts —
        // they carry a duration AND the curve the spec pairs with it, so each is the runtime's
        // MotionSpec, as C#'s is, holding the preset it names.
        foreach (var field in scale.GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => f.FieldType == typeof(MotionSpec)))
        {
            var role = (MotionSpec)field.GetValue(null)!;
            ts.AppendLine($"  {Camel(field.Name)}: new MotionSpec({Num(role.DurationMs)}, Curve.{Camel(CurveName(role.Curve))}),");
        }

        // The exit's rule, `enterMs * 2 / 3` in C#'s int arithmetic: the product wraps and the quotient drops its fraction.
        if (scale == typeof(Motion)) ts.AppendLine($"  {Camel(nameof(Motion.ExitFor))}: (enterMs: number): number => (Math.imul(enterMs, 2) / 3) | 0,");

        ts.AppendLine("} as const;");
    }

    /// <summary>
    /// The class of the roles a theme states (C# <see cref="MotionRoles"/>), written here because its defaults ARE the
    /// presets above: every role the record has, each the preset of its own name.
    /// </summary>
    private static void AppendMotionRoles(CodeWriter ts)
    {
        var roles = ThemeBridge.Roles(MotionRoles.Default).ToList();
        ts.AppendLine();
        ts.AppendLine("/**");
        ts.AppendLine(" * How a theme times the movements it has a role for (C# `MotionRoles`): built from the config bag an object");
        ts.AppendLine(" * initializer or a `with` lowers to, where a role left out is the design system's own.");
        ts.AppendLine(" */");
        ts.AppendLine("export class MotionRoles {");
        foreach (var (name, _) in roles) ts.AppendLine($"  readonly {name}: MotionSpec;");
        ts.AppendLine();
        ts.AppendLine("  constructor(config?: Partial<MotionRoles>) {");
        foreach (var (name, role) in roles) ts.AppendLine($"    this.{name} = config?.{name} ?? {Preset(name, role)};");
        ts.AppendLine("  }");
        ts.AppendLine();
        ts.AppendLine("  static readonly default = new MotionRoles();");
        ts.AppendLine("}");
        ts.AppendLine("hashesByValue(MotionRoles);");
    }

    /// <summary>The preset a role's default is, by its own name: a default that is another value has no name to be written by.</summary>
    private static string Preset(string name, MotionSpec role) =>
        typeof(Motion).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Any(field => Camel(field.Name) == name && field.GetValue(null) is MotionSpec preset && preset == role)
            ? $"Motion.{name}"
            : throw new NotSupportedException($"MotionRoles' default for '{name}' is not Motion's role of that name.");

    /// <summary>The roles a theme states of its own, each as its duration and its curve's data.</summary>
    private static string OwnRoles(MotionRoles roles) => string.Join(", ", ThemeBridge.Roles(roles).Select(role =>
        $"{role.Name}: new MotionSpec({Num(role.Role.DurationMs)}, {{ x1: {Single(role.Role.Curve.X1)}, y1: {Single(role.Role.Curve.Y1)}, "
        + $"x2: {Single(role.Role.Curve.X2)}, y2: {Single(role.Role.Curve.Y2)} }})"));

    /// <summary>The bezier's DECLARED name, so a role emits `Curve.standard` and not a raw tuple.</summary>
    private static string CurveName(Curve curve) =>
        typeof(Curve).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(Curve))
            .First(f => ((Curve)f.GetValue(null)!).Equals(curve)).Name;

    /// <summary>
    /// The CONTROL LADDER (spec A12) — one method per measurement, each a switch over
    /// <see cref="SizeVariant"/>, reflected so a new rung never needs a generator edit.
    /// </summary>
    private static void AppendSizing(CodeWriter ts)
    {
        ts.AppendLine();
        ts.AppendLine("/** The control ladder — every control of a given size measures the same (spec A12). */");
        ts.AppendLine("export const Sizing = {");
        foreach (var method in typeof(Sizing).GetMethods(BindingFlags.Public | BindingFlags.Static)
                     .Where(m => m.ReturnType == typeof(float)
                                 && m.GetParameters() is { Length: 1 or 2 } parameters
                                 && parameters[0].ParameterType == typeof(SizeVariant)
                                 && (parameters.Length == 1
                                     || parameters[1].ParameterType == typeof(Density)))
                     .OrderBy(m => m.Name, StringComparer.Ordinal))
        {
            // A rung may be density-aware (two parameters) or not (one) — the generator reads which
            // from the SIGNATURE, so adding density to another rung never needs an edit here.
            var dense = method.GetParameters().Length == 2;
            ts.AppendLine(dense
                ? $"  {Camel(method.Name)}(size: string, density = 'comfortable'): number {{"
                : $"  {Camel(method.Name)}(size: string): number {{");
            if (dense)
            {
                ts.AppendLine("    if (density === 'compact') {");
                AppendSizeSwitch(ts, method, Density.Compact, "      ");
                ts.AppendLine("    }");
            }
            AppendSizeSwitch(ts, method, Density.Comfortable, "    ");
            ts.AppendLine("  },");
        }

        // Rungs with NO size axis at all — a switch, a checkbox and a radio have one of each, and
        // only the density moves them. Same reflection rule: the signature says what the twin gets.
        foreach (var method in typeof(Sizing).GetMethods(BindingFlags.Public | BindingFlags.Static)
                     .Where(m => m.ReturnType == typeof(float)
                                 && m.GetParameters() is [{ ParameterType: var only }]
                                 && only == typeof(Density))
                     .OrderBy(m => m.Name, StringComparer.Ordinal))
        {
            ts.AppendLine($"  {Camel(method.Name)}(density = 'comfortable'): number {{");
            ts.AppendLine($"    return density === 'compact' "
                + $"? {Num((float)method.Invoke(null, [Density.Compact])!)} "
                + $": {Num((float)method.Invoke(null, [Density.Comfortable])!)};");
            ts.AppendLine("  },");
        }

        // …and the plain constants of the ladder.
        foreach (var field in typeof(Sizing).GetFields(BindingFlags.Public | BindingFlags.Static)
                     .Where(f => f.IsLiteral && f.FieldType == typeof(float))
                     .OrderBy(f => f.Name, StringComparer.Ordinal))
        {
            ts.AppendLine($"  {Camel(field.Name)}: {Num((float)field.GetRawConstantValue()!)},");
        }
        ts.AppendLine("};");
    }

    /// <summary>One switch over the size rungs, at a given density.</summary>
    private static void AppendSizeSwitch(CodeWriter ts, MethodInfo method, Density density, string indent)
    {
        ts.AppendLine($"{indent}switch (size) {{");
        foreach (var size in Enum.GetValues<SizeVariant>())
        {
            object?[] args = method.GetParameters().Length == 2 ? [size, density] : [size];
            var value = Num((float)method.Invoke(null, args)!);
            ts.AppendLine($"{indent}  case '{Camel(size.ToString())}': return {value};");
        }
        // The C# switch refuses a value that is no size, and so does this one.
        ts.AppendLine($"{indent}  default: throw refusedValue('size', size, 'A size the control ladder has no rung for.', String);");
        ts.AppendLine($"{indent}}}");
    }

    private static void AppendVariantColors(CodeWriter ts, IAppTheme theme)
    {
        ts.AppendLine();
        ts.AppendLine("const variantColors: Record<string, VariantColors> = {");
        foreach (var variant in Enum.GetValues<Variant>())
        {
            var colors = theme.Colors(variant);
            ts.AppendLine($"  {Camel(variant.ToString())}: new VariantColors(");
            ts.AppendLine($"    {Token(colors.Base)},");
            ts.AppendLine($"    {Token(colors.OnBase)},");
            ts.AppendLine($"    {Token(colors.Pressed)},");
            ts.AppendLine($"    {Token(colors.Subtle)},");
            ts.AppendLine($"    {Token(colors.OnSubtle)},");
            ts.AppendLine("  ),");
        }
        ts.AppendLine("};");
    }

    /// <summary>A family as its twin is built: its name, which the face rule keeps safe inside single
    /// quotes, and each file it ships, whose names no rule vets and so are written as JSON strings.</summary>
    private static string Family(FontFamily family) =>
        $"new FontFamily('{family.Name}', [" + string.Join(", ", family.Files.Select(file =>
            $"new FontFile({JsonSerializer.Serialize(file.Assembly)}, {JsonSerializer.Serialize(file.Resource)}, "
            + $"{file.MinWeight.ToString(CultureInfo.InvariantCulture)}, {file.MaxWeight.ToString(CultureInfo.InvariantCulture)}, "
            + $"{(file.Italic ? "true" : "false")})")) + "])";

    private static void AppendTypeScale(CodeWriter ts, IAppTheme theme)
    {
        ts.AppendLine();
        ts.AppendLine("const typeScale: Record<string, TypeStyle> = {");
        foreach (var role in Enum.GetValues<TypeRole>())
        {
            var style = theme.Type(role);
            ts.AppendLine(
                $"  {Camel(role.ToString())}: new TypeStyle({Exact(style.Size)}, {Exact(style.LineHeight)}, " +
                $"'{Camel(style.Weight.ToString())}', {Exact(style.Tracking)}, {Scaling(style.Scaling)}),");
        }
        ts.AppendLine("};");
    }

    /// <summary>A scaling as its twin is built: the platform's own curve, a linear growth with its
    /// ceiling when it has one, or a table whose every stop is written with every digit its single holds.</summary>
    private static string Scaling(TypeScaling scaling) => scaling.Kind switch
    {
        TypeScalingKind.Linear => scaling.Ceiling is { } ceiling
            ? $"TypeScaling.linear({Exact(scaling.Growth)}, {Exact(ceiling)})"
            : $"TypeScaling.linear({Exact(scaling.Growth)})",
        TypeScalingKind.Stops => "TypeScaling.stops([" + string.Join(", ", scaling.Table!.Select(stop =>
            $"new TypeStop({Single(stop.Scale)}, {Single(stop.Size)}, {Single(stop.LineHeight)})")) + "])",
        _ => "TypeScaling.platform",
    };

    private static void AppendElevations(CodeWriter ts, IAppTheme theme)
    {
        ts.AppendLine();
        ts.AppendLine("const elevations: ShadowSpec[][] = [");
        for (var level = 0; level <= 5; level++)
        {
            var shadows = theme.Elevation(level).Select(spec =>
            {
                var shadow = $"new ShadowSpec({Num(spec.OffsetX)}, {Num(spec.OffsetY)}, {Num(spec.Blur)}, {Num(spec.Spread)}, {Token(spec.Color)})";
                return spec.Inner ? $"Object.assign({shadow}, {{ inner: true }})" : shadow;
            });
            ts.AppendLine($"  [{string.Join(", ", shadows)}],");
        }
        ts.AppendLine("];");
    }

    private static void AppendShape(CodeWriter ts, IAppTheme theme)
    {
        ts.AppendLine();
        ts.AppendLine("const shapeScale: Record<string, number> = {");
        foreach (ShapeScale scale in Enum.GetValues<ShapeScale>())
            ts.AppendLine($"  {Camel(scale.ToString())}: {Num(theme.Shape(scale))},");
        ts.AppendLine("};");
    }

    private static void AppendTheme(CodeWriter ts, IAppTheme theme)
    {
        AppendDataPalette(ts, theme.Data);
        ts.AppendLine();
        // The fallback a slot record states of its own (C# `ButtonTheme.Default`), written once from the C# value and handed to
        // the twin of its record, which a component merges under the theme's slot.
        foreach (var fallback in ThemeBridge.Defaults())
        {
            var record = fallback.GetType();
            ts.AppendLine($"/** C# `{record.Name}.Default`: what a theme that states no recipe is drawn by. Defined before the theme, whose slot is it. */");
            ts.AppendLine($"{record.Name}.defineDefault({Camel(record.Name)}({ThemeBridge.SlotJson(fallback)}));");
        }
        ts.AppendLine();
        ts.AppendLine("export const photonTheme: AppTheme = {");
        // Every ColorToken property of the theme CONTRACT, in declaration order — new tokens flow
        // through automatically (and the TS AppTheme interface fails compilation until it catches up).
        foreach (var property in typeof(IAppTheme).GetProperties()
                     .Where(p => p.PropertyType == typeof(ColorToken)))
        {
            var token = (ColorToken)property.GetValue(theme)!;
            ts.AppendLine($"  {Camel(property.Name)}: {Token(token)},");
        }
        ts.AppendLine("  data: defaultData,");
        // The theme's own records (IAppTheme.Values). The runtime's default theme carries none, and a record is
        // revived from the JSON the server writes with a twin only a read names, which a module of constants has
        // not: a theme with records reaches the browser through the bridge.
        if (theme.Values.All.Count > 0)
            throw new NotSupportedException(
                $"The runtime's default theme carries no record of its own, and {theme.GetType().Name} carries "
                + $"{theme.Values.All.Count}: its records reach the browser through the theme bridge.");
        ts.AppendLine("  values: ThemeValues.none,");
        ts.AppendLine($"  disabledOpacity: {Num(theme.DisabledOpacity)},");
        // The spacing scale, always: transpiled `context.Theme.Spacing` reads `theme.spacing`, so a theme that names no other
        // grid than the default one carries the default (the bridge's wire omits it, and the browser's theme fills it in).
        ts.AppendLine(theme.Spacing == SpaceScale.Default
            ? "  spacing: SpaceScale.default,"
            : $"  spacing: new SpaceScale({{ {string.Join(", ", Enum.GetValues<SpaceStep>().Where(step => step != SpaceStep.None).Select(step => $"{Camel(step.ToString())}: {Num(theme.Spacing.Of(step))}"))} }}),");
        // The motion roles, always, for the same reason.
        ts.AppendLine(theme.MotionRoles == MotionRoles.Default
            ? "  motionRoles: MotionRoles.default,"
            : $"  motionRoles: new MotionRoles({{ {OwnRoles(theme.MotionRoles)} }}),");
        // The code face, when the theme names one. `IsWellFormed` rather than `Usable` on purpose:
        // this runs at CODEGEN time, where there is no frame and no run tally to record a miss into.
        // The predicate is also what makes the single quotes below safe — it admits letters, digits,
        // space and `-_.+` and nothing that means anything to a TypeScript string.
        if (theme.MonoFamily is { Name.Length: > 0 } mono && FaceName.IsWellFormed(mono.Name))
            ts.AppendLine($"  monoFamily: {Family(mono)},");
        // The text face by the same rule, and the selected text's colour when the theme names one:
        // the two members of the document the ColorToken loop above cannot carry.
        if (theme.TextFamily is { Name.Length: > 0 } text && FaceName.IsWellFormed(text.Name))
            ts.AppendLine($"  textFamily: {Family(text)},");
        if (theme.OnSelection is { } onSelection)
            ts.AppendLine($"  onSelection: {Token(onSelection)},");
        // The component slots (docs/ELEMENT-TREE-PLAN.md §3.10) the theme fills, each built from the
        // JSON the bridge writes for it, so a materialized theme and this one hold the same records.
        // A slot that IS its record's default is that default, as the bridge writes it for the browser.
        foreach (var (name, slot) in ThemeBridge.Slots(theme))
            ts.AppendLine(ThemeBridge.IsItsRecordsDefault(slot)
                ? $"  {name}: {slot.GetType().Name}.default,"
                : $"  {name}: {Camel(slot.GetType().Name)}({ThemeBridge.SlotJson(slot)}),");
        ts.AppendLine("  colors(variant: string): VariantColors {");
        ts.AppendLine($"    return variantColors[variant] ?? variantColors.{Camel(nameof(Variant.Primary))};");
        ts.AppendLine("  },");
        ts.AppendLine("  type(role: string): TypeStyle {");
        ts.AppendLine($"    return typeScale[role] ?? typeScale.{Camel(nameof(TypeRole.BodyL))};");
        ts.AppendLine("  },");
        ts.AppendLine("  elevation(level: number): ShadowSpec[] {");
        ts.AppendLine("    return elevations[Math.max(0, Math.min(5, Math.trunc(level)))];");
        ts.AppendLine("  },");
        ts.AppendLine("  shape(scale: string): number {");
        ts.AppendLine("    return shapeScale[scale] ?? shapeScale.medium;");
        ts.AppendLine("  },");
        ts.AppendLine("  code(kind: string): ColorToken {");
        // The kinds the theme colours on its own, and codeTokenColor for the rest, which is the palette's default.
        foreach (var kind in Enum.GetValues<CodeTokenKind>().Where(kind => theme.Code(kind) != CodeInk.Of(theme, kind)))
            ts.AppendLine($"    if (kind === '{Camel(kind.ToString())}') return {Token(theme.Code(kind))};");
        ts.AppendLine("    return codeTokenColor(this, kind);");
        ts.AppendLine("  },");
        ts.AppendLine("};");
        ts.AppendLine();
        // A class, as in C#: an app may register it (`AddSingleton<IAppTheme, PhotonTheme>()`), and what the container builds is
        // written `new PhotonTheme()`. The interface of its name says what one holds, which `Object.assign` tells no type of.
        ts.AppendLine("export interface PhotonTheme extends AppTheme {}");
        ts.AppendLine("/** The default theme by its name in C#: `PhotonTheme.Instance`, and `new PhotonTheme()` for another of it. */");
        ts.AppendLine("export class PhotonTheme {");
        ts.AppendLine("  static readonly instance: AppTheme = Object.setPrototypeOf(photonTheme, PhotonTheme.prototype);");
        ts.AppendLine("  constructor() {");
        ts.AppendLine("    Object.assign(this, photonTheme);");
        ts.AppendLine("  }");
        ts.AppendLine("}");
    }

    /// <summary>The data palette (C# <c>IAppTheme.Data</c>), emitted from the values the theme holds and
    /// assigned to <c>DataPalette.default</c> here — this module is the one that knows the values, so no
    /// hex is ever written twice.</summary>
    private static void AppendDataPalette(CodeWriter ts, DataPalette data)
    {
        ts.AppendLine();
        ts.AppendLine("// The data palette: eight series slots in a FIXED order, the sequential ramp, the diverging");
        ts.AppendLine("// pair, the de-emphasis gray and the four status steps (C# `DataPalette.Default`).");
        ts.AppendLine("const defaultData = new DataPalette(");
        AppendTokenList(ts, data.Series);
        AppendTokenList(ts, data.Sequential);
        ts.AppendLine($"  new DivergingScale({Token(data.Diverging.Negative)}, {Token(data.Diverging.Midpoint)}, {Token(data.Diverging.Positive)}),");
        ts.AppendLine($"  {Token(data.Other)},");
        ts.AppendLine("  new StatusScale(");
        ts.AppendLine($"    {Token(data.Status.Good)},");
        ts.AppendLine($"    {Token(data.Status.Warning)},");
        ts.AppendLine($"    {Token(data.Status.Serious)},");
        ts.AppendLine($"    {Token(data.Status.Critical)},");
        ts.AppendLine("  ),");
        ts.AppendLine(");");
        ts.AppendLine("DataPalette.default = defaultData;");
    }

    private static void AppendTokenList(CodeWriter ts, IReadOnlyList<ColorToken> tokens)
    {
        ts.AppendLine("  [");
        foreach (var token in tokens) ts.AppendLine($"    {Token(token)},");
        ts.AppendLine("  ],");
    }

    // A token that differs from Standard at More or at Medium carries its More pair too, as the C# token does: a
    // tile's contrast variants read it (#1937), where every other colour reaches More through its theme
    // variable. Its Medium pair follows when that is not its More pair.
    private static string Token(ColorToken token)
    {
        var text = $"t({Color(token.Light)}, {Color(token.Dark)})";
        if (token.DiffersAtMore || token.DiffersAtMedium)
            text += $".withMore({Color(token.MoreLight)}, {Color(token.MoreDark)})";
        if (token.DiffersAtMedium)
            text += $".withMedium({Color(token.MediumLight)}, {Color(token.MediumDark)})";
        return text;
    }

    private static string Color(Color color) => $"c({color.R}, {color.G}, {color.B}, {color.A})";

    private static string Num(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);

    /// <summary>A float as the shortest text that reads back as the same float: a type style's numbers, which the twin's
    /// constructor rounds to the single and the lowering divides, as the theme's wire writes them (<c>ThemeBridge</c>).</summary>
    private static string Exact(float value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>A float as the double that holds it, every digit kept, as eqc writes a float constant.</summary>
    private static string Single(float value) => ((double)value).ToString("R", CultureInfo.InvariantCulture);

    private static string Camel(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
