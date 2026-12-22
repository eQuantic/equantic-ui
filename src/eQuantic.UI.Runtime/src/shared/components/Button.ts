import { $SizeVariantValue, $VariantValue, Box, BoxStyle, BuildContext, ButtonTheme, ContentStyle, CornerRadii, EdgeInsets, Pressable, Row, SizeValue, Spinner, StatelessComponent, StyleDiff, TypeStyle, VisualNode } from "../runtime-exports";
import { ControlMetrics$gap } from "./ControlMetrics$gap";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$icon } from "./ControlMetrics$icon";
import { ControlMetrics$labelSize } from "./ControlMetrics$labelSize";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";
import { ControlMetrics$radius } from "./ControlMetrics$radius";

export class Button extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Button';
    declare child: VisualNode;
    declare variant: $VariantValue;
    declare size: $SizeVariantValue;
    declare onPressed: (() => void) | null;
    declare style: any;
    declare disabled: boolean;
    declare expand: boolean;
    declare initialFocus: boolean;
    declare leading: any;
    declare loading: boolean;

    constructor(child?: any, variant: any = 'primary', size: any = 'medium', onPressed: any = null, style: any = null, leading: any = null, disabled: any = false, expand: any = false, initialFocus: any = false, loading: any = false, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (variant !== undefined) this.variant = variant;
        if (size !== undefined) this.size = size;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (leading !== undefined) this.leading = leading;
        if (disabled !== undefined) this.disabled = disabled;
        if (expand !== undefined) this.expand = expand;
        if (initialFocus !== undefined) this.initialFocus = initialFocus;
        if (loading !== undefined) this.loading = loading;
        if (this.variant === undefined) this.variant = 'primary';
        if (this.size === undefined) this.size = 'small';
        if (this.disabled === undefined) this.disabled = false;
        if (this.expand === undefined) this.expand = false;
        if (this.initialFocus === undefined) this.initialFocus = false;
        if (this.loading === undefined) this.loading = false;
        this.child = child;
        this.leading = leading;
        this.variant = variant;
        this.size = size;
        this.onPressed = onPressed;
        this.style = style;
        this.disabled = disabled;
        this.expand = expand;
        this.initialFocus = initialFocus;
        this.loading = loading;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let colors = theme.colors(this.variant);
        let slot = ButtonTheme.merge(theme.button, this.style);
        let ladder = (slot?.controls ?? null);
        let height = ControlMetrics$height(context, this.size, ladder);
        let padX = ControlMetrics$paddingX(context, this.size, ladder);
        let gap = ControlMetrics$gap(context, this.size, ladder);
        let labelSize = ControlMetrics$labelSize(context, this.size, ladder);
        let iconSize = ControlMetrics$icon(context, this.size, ladder);
        let radius = ControlMetrics$radius(context, this.size, ladder, theme.shape(this.size === 'xLarge' ? 'large' : 'medium'));
        if (this.variant === 'link') padX = slot?.linkPaddingX ?? 6;
        let fill = (($0) => (($0 === 'outline' || $0 === 'ghost') || $0 === 'link'))(this.variant) ? null : colors.base;
        let textColor = colors.onBase;
        let borderWidth = this.variant === 'outline' ? slot?.outlineWidth ?? 1 : 0;
        let borderColor = slot?.outlineColor ?? theme.borderStrong;
        let quietFill = slot?.quietFill ?? theme.surfaceSubtle;
        let inert = this.disabled || this.loading;
        if (inert) {
            let opacity = theme.disabledOpacity;
            let filled: any; 
            if ((filled = fill) != null) fill = filled.withOpacity(opacity);
            textColor = textColor.withOpacity(opacity);
            borderColor = borderColor.withOpacity(opacity);
        }
        let look = new ContentStyle({ role: 'label', type: TypeStyle.ofSize(labelSize, slot?.labelWeight ?? 'semiBold', slot?.labelTracking ?? Math.fround(0.1)), maxLines: 1, iconSize: iconSize });
        let content = new Row(gap, 'start', 'center', false, null, null, { height: SizeValue.fill, main: 'center', cross: 'center' });
        if (this.loading) content.add(new Spinner(iconSize, textColor)); else { let leading: any; if ((leading = this.leading) != null) content.add(leading); }
        content.add(this.child);
        let pressedFill = (() => { const $s = this.variant; if ($s === 'link') return null; if (($s === 'outline' || $s === 'ghost')) return quietFill; return colors.pressed; })();
        let hoverFill = (() => { const $s = this.variant; if ($s === 'link') return null; if (($s === 'outline' || $s === 'ghost')) return quietFill; return colors.hover; })();
        let container = new Box(new BoxStyle({ height: height, width: this.expand ? SizeValue.fill : SizeValue.hug, minWidth: slot?.minWidth ?? 64, padding: EdgeInsets.symmetric(padX, 0), background: fill, cornerRadius: new CornerRadii(radius), borderWidth: borderWidth, borderColor: borderColor, foreground: textColor, content: look, hover: inert || hoverFill == null ? null : new StyleDiff({ background: hoverFill }), pressed: inert || pressedFill == null ? null : new StyleDiff({ background: pressedFill }) }), content);
        return new Pressable(container, inert ? null : this.onPressed, null, null, inert, null, 'button', true, this.initialFocus);
    }
}

