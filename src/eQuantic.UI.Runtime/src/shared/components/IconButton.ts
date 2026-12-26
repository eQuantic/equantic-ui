import { $IconButtonKindValue, $SizeVariantValue, Box, BoxStyle, BuildContext, ControlsTheme, IconButtonTheme, PartStyle, Pressable, StatelessComponent, StyleDiff, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$laid } from "./ControlMetrics$laid";
import { ControlMetrics$outlineWidth } from "./ControlMetrics$outlineWidth";

export class IconButton extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.IconButton';
    declare icon: VisualNode;
    declare label: string;
    declare kind: $IconButtonKindValue;
    declare size: any;
    declare onPressed: (() => void) | null;
    declare disabled: boolean;
    declare style: any;
    declare selected: boolean;
    declare selectedIcon: any;

    constructor(icon?: any, label?: any, kind: any = 'standard', size: any = null, onPressed: any = null, style: any = null, selectedIcon: any = null, props?: any) {
        super();
        if (icon !== undefined) this.icon = icon;
        if (label !== undefined) this.label = label;
        if (kind !== undefined) this.kind = kind;
        if (size !== undefined) this.size = size;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (selectedIcon !== undefined) this.selectedIcon = selectedIcon;
        if (this.kind === undefined) this.kind = 'standard';
        if (this.disabled === undefined) this.disabled = false;
        if (this.selected === undefined) this.selected = false;
        this.icon = icon;
        this.selectedIcon = selectedIcon;
        this.label = label;
        this.kind = kind;
        this.size = size;
        this.onPressed = onPressed;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = theme.iconButton;
        let own = IconButtonTheme.default;
        let floor = (slot === own) ? null : own;
        let ladder = ControlsTheme.merge((slot?.controls ?? null), (this.style?.controls ?? null));
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'medium', ladder, (floor?.controls ?? null));
        let side = ControlMetrics$height(context, size, ladder, (floor?.controls ?? null));
        let outline = ControlMetrics$outlineWidth(context, size, ladder, (floor?.controls ?? null));
        let laid: PartStyle | null = null;
        if (!(floor == null)) laid = ControlMetrics$laid(context, size, floor.controls, laid, (floor.container?.of(this.kind) ?? null));
        laid = ControlMetrics$laid(context, size, theme.controls, laid);
        laid = ControlMetrics$laid(context, size, (slot?.controls ?? null), laid, (slot?.container?.of(this.kind) ?? null));
        laid = ControlMetrics$laid(context, size, (this.style?.controls ?? null), laid, (this.style?.container?.of(this.kind) ?? null));
        if (this.selected || !(this.selectedIcon == null)) {
            if (!(floor == null)) laid = this.toggled(size, floor.controls, floor, laid);
            laid = this.toggled(size, theme.controls, null, laid);
            laid = this.toggled(size, (slot?.controls ?? null), slot, laid);
            laid = this.toggled(size, (this.style?.controls ?? null), this.style, laid);
        }
        let look = new PartStyle({ ...(laid ?? new PartStyle()), role: null, type: null });
        let wide: any; 
        if ((wide = outline) != null) look = look.withOutlineWidth(wide);
        let built = look.applyTo(new BoxStyle({ width: side, height: side }), theme, 'primary', this.disabled);
        let selectedIcon: any; 
        let shown = this.selected && (selectedIcon = this.selectedIcon) != null ? selectedIcon : this.icon;
        let content = VisualNodeExtensions.centered(new Box(new BoxStyle({ foreground: built.foreground, content: built.content, hover: IconButton.ink(built.hover), focus: IconButton.ink(built.focus), pressed: IconButton.ink(built.pressed) }), shown));
        let box = new Box(new BoxStyle({ ...built, foreground: null, content: null }), content);
        return new Pressable(box, this.disabled ? null : this.onPressed, { disabled: this.disabled, label: this.label, selected: this.selectedIcon == null && !this.selected ? null : this.selected });
    }

    toggled(size: $SizeVariantValue, ladder: any, layer: any, under: any) {
        if (!this.selected) return PartStyle.merge(under, (layer?.unselected?.of(this.kind) ?? null));
        let sized = PartStyle.merge(under, (ladder?.selected?.of(size) ?? null));
        return PartStyle.merge(sized, (layer?.selected?.of(this.kind) ?? null));
    }

    static ink(state: any) {
        let ink: any; 
        return (ink = (state?.foreground ?? null)) != null ? new StyleDiff({ foreground: ink }) : null;
    }
}

