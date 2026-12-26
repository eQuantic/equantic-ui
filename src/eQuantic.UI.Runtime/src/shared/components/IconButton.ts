import { $eq, $SizeVariantValue, Border, Box, BoxStyle, BuildContext, ContentStyle, CornerRadii, IconButtonTheme, Pressable, StatelessComponent, StyleDiff, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";

export class IconButton extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.IconButton';
    declare icon: VisualNode;
    declare label: string;
    declare kind: string;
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
        let primary = theme.colors('primary');
        let slot = IconButtonTheme.merge(theme.iconButton, this.style);
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'medium', (slot?.controls ?? null));
        let side = ControlMetrics$height(context, size, (slot?.controls ?? null));
        let iconSize = slot?.iconSize?.of(size) ?? (() => { const $s = size; if ($s === 'xSmall') return 16; if ($s === 'small') return 16; if ($s === 'medium') return 20; if ($s === 'large') return 24; if ($s === 'xLarge') return 24; return $eq.exceptions.raise($eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A size an icon button has no glyph for.', { paramName: 'Size', actualValue: $eq.box(size, 'eQuantic.UI.Primitives.SizeVariant', { names: ['Small', 'Medium', 'Large', 'XLarge', 'XSmall'], keys: ['small', 'medium', 'large', 'xLarge', 'xSmall'], values: [0, 1, 2, 3, 4], flags: false, digits: 2, unsigned: true }) })); })();
        let quietFill = slot?.quietFill ?? theme.surfaceSubtle;
        let tonalPress = primary.pressed.withOpacity(slot?.tonalPressOpacity ?? Math.fround(0.24));
        let fill = (() => { const $s = this.kind; if ($s === 'tonal') return primary.subtle; if ($s === 'filled') return primary.base; return null; })();
        let tint = (() => { const $s = this.kind; if ($s === 'filled') return primary.onBase; if ($s === 'tonal') return primary.onSubtle; return this.selected ? primary.base : slot?.glyphColor ?? theme.textSecondary; })();
        if (this.disabled) {
            let opacity = theme.disabledOpacity;
            let filled: any; 
            if ((filled = fill) != null) fill = filled.withOpacity(opacity);
            tint = tint.withOpacity(opacity);
        }
        let selectedIcon: any; 
        let shown = this.selected && (selectedIcon = this.selectedIcon) != null ? selectedIcon : this.icon;
        let content = VisualNodeExtensions.centered(new Box(new BoxStyle({ foreground: tint, content: new ContentStyle({ iconSize: iconSize }) }), shown));
        let pressedFill = (() => { const $s = this.kind; if ($s === 'filled') return primary.pressed; if ($s === 'tonal') return tonalPress; return quietFill; })();
        let hoverFill = (() => { const $s = this.kind; if ($s === 'filled') return primary.hover; if ($s === 'tonal') return primary.subtle.midpointWith(tonalPress); return quietFill; })();
        let box = new Box(new BoxStyle({ width: side, height: side, background: fill, cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('full')), border: new Border(this.kind === 'outline' ? slot?.outlineWidth ?? 1 : 0, slot?.outlineColor ?? theme.borderStrong), hover: this.disabled ? null : new StyleDiff({ background: hoverFill }), pressed: this.disabled ? null : new StyleDiff({ background: pressedFill }) }), content);
        return new Pressable(box, this.disabled ? null : this.onPressed, { disabled: this.disabled, label: this.label, selected: this.selectedIcon == null && !this.selected ? null : this.selected });
    }
}

