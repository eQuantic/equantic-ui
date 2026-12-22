import { $SizeVariantValue, Box, BoxStyle, BuildContext, ContentStyle, CornerRadii, IconButtonTheme, Pressable, StatelessComponent, StyleDiff, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$atSize } from "./ControlMetrics$atSize";
import { ControlMetrics$height } from "./ControlMetrics$height";

export class IconButton extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.IconButton';
    declare icon: VisualNode;
    declare label: string;
    declare kind: string;
    declare size: $SizeVariantValue;
    declare onPressed: (() => void) | null;
    declare disabled: boolean;
    declare style: any;
    declare selected: boolean;
    declare selectedIcon: any;

    constructor(icon?: any, label?: any, kind: any = 'standard', size: any = 'medium', onPressed: any = null, style: any = null, selectedIcon: any = null, disabled: any = false, selected: any = false, props?: any) {
        super();
        if (icon !== undefined) this.icon = icon;
        if (label !== undefined) this.label = label;
        if (kind !== undefined) this.kind = kind;
        if (size !== undefined) this.size = size;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (selectedIcon !== undefined) this.selectedIcon = selectedIcon;
        if (disabled !== undefined) this.disabled = disabled;
        if (selected !== undefined) this.selected = selected;
        if (this.kind === undefined) this.kind = 'standard';
        if (this.size === undefined) this.size = 'small';
        if (this.disabled === undefined) this.disabled = false;
        if (this.selected === undefined) this.selected = false;
        this.icon = icon;
        this.selectedIcon = selectedIcon;
        this.label = label;
        this.kind = kind;
        this.size = size;
        this.onPressed = onPressed;
        this.style = style;
        this.disabled = disabled;
        this.selected = selected;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let primary = theme.colors('primary');
        let slot = IconButtonTheme.merge(theme.iconButton, this.style);
        let side = ControlMetrics$height(context, this.size, (slot?.controls ?? null));
        let iconSize = ControlMetrics$atSize((slot?.iconSize ?? null), this.size) ?? (() => { const $s = this.size; if ($s === 'small') return 16; if ($s === 'medium') return 20; return 24; })();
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
        let box = new Box(new BoxStyle({ width: side, height: side, background: fill, cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('full')), borderWidth: this.kind === 'outline' ? slot?.outlineWidth ?? 1 : 0, borderColor: slot?.outlineColor ?? theme.borderStrong, hover: this.disabled ? null : new StyleDiff({ background: hoverFill }), pressed: this.disabled ? null : new StyleDiff({ background: pressedFill }) }), content);
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
        return new Pressable(($n0 = box, $n1 = this.disabled ? null : this.onPressed, $n2 = this.disabled, $n3 = this.label, $n4 = this.selectedIcon == null && !this.selected ? null : this.selected, $n0), $n1, $n3, $n4, $n2);
    }
}

