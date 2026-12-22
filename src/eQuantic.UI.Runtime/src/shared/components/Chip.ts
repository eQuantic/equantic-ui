import { $VariantValue, Box, BoxStyle, BuildContext, ChipTheme, ContentStyle, CornerRadii, EdgeInsets, Icon, IconGlyph, Pressable, Row, SizeValue, StatelessComponent, StyleDiff, TypeStyle, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { SdkStrings } from "./SdkStrings";

export class Chip extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Chip';
    declare child: VisualNode;
    declare avatar: any;
    declare kind: string;
    declare selected: boolean;
    declare onPressed: (() => void) | null;
    declare onRemove: (() => void) | null;
    declare variant: $VariantValue;
    declare style: any;

    constructor(child?: any, kind: any = 'filter', selected: any = false, onPressed: any = null, onRemove: any = null, avatar: any = null, style: any = null, variant: any = 'secondary', props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (kind !== undefined) this.kind = kind;
        if (selected !== undefined) this.selected = selected;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (onRemove !== undefined) this.onRemove = onRemove;
        if (avatar !== undefined) this.avatar = avatar;
        if (style !== undefined) this.style = style;
        if (variant !== undefined) this.variant = variant;
        if (this.kind === undefined) this.kind = 'filter';
        if (this.selected === undefined) this.selected = false;
        if (this.variant === undefined) this.variant = 'primary';
        this.child = child;
        this.avatar = avatar;
        this.kind = kind;
        this.selected = selected;
        this.onPressed = onPressed;
        this.onRemove = onRemove;
        this.style = style;
        this.variant = variant;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let primary = theme.colors('primary');
        let tint = theme.colors(this.variant);
        let slot = ChipTheme.merge(theme.chip, this.style);
        let quietFill = slot?.fill ?? theme.surfaceSubtle;
        let fill = (() => { const $s = this.kind; if (($s === 'filter') && (this.selected)) return primary.subtle; if ($s === 'filter') return null; if ($s === 'tag') return tint.subtle; return quietFill; })();
        let textColor = (() => { const $s = this.kind; if (($s === 'filter') && (this.selected)) return primary.onSubtle; if ($s === 'tag') return tint.onSubtle; return theme.textPrimary; })();
        let iconSize = slot?.iconSize ?? 16;
        let look = new ContentStyle({ role: 'caption', type: new TypeStyle(slot?.labelSize ?? 13, slot?.labelLineHeight ?? 16, slot?.labelWeight ?? 'semiBold', slot?.labelTracking ?? 0, Math.fround(1.3)), maxLines: 1, iconSize: iconSize });
        let content = new Row(slot?.gap ?? 6, 'start', 'center', false, null, null, { main: 'center', height: SizeValue.fill });
        if (this.kind === 'filter' && this.selected) {
            content.add(new Icon(IconGlyph.fromIcons('check'), iconSize, textColor));
        } else { let avatar: any; if ((avatar = this.avatar) != null) {
            content.add(avatar);
        } }
        content.add(this.child);
        if (this.kind === 'input' && this.onRemove != null) {
            content.add(new Pressable(new Icon(IconGlyph.fromIcons('close'), slot?.removeIconSize ?? 20, theme.textMuted), this.onRemove, SdkStrings.remove));
        }
        let hoverFill = this.kind === 'filter' && this.onPressed != null ? this.selected ? primary.subtle.midpointWith(primary.base) : quietFill : null;
        let pressedFill = this.kind === 'filter' && this.onPressed != null ? this.selected ? primary.pressed.withOpacity(slot?.pressOpacity ?? Math.fround(0.24)) : quietFill : null;
        let box = new Box(new BoxStyle({ height: ControlMetrics$height(context, 'small', (slot?.controls ?? null)), padding: EdgeInsets.symmetric(slot?.paddingX ?? 12, 0), background: fill, cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('full')), borderWidth: this.kind === 'filter' ? this.selected ? slot?.selectedBorderWidth ?? 1 : slot?.outlineWidth ?? 1 : 0, borderColor: this.selected ? primary.base : slot?.outlineColor ?? theme.borderStrong, foreground: textColor, content: look, hover: hoverFill == null ? null : new StyleDiff({ background: hoverFill }), pressed: pressedFill == null ? null : new StyleDiff({ background: pressedFill }) }), content);
        return this.kind === 'filter' && this.onPressed != null ? new Pressable(box, this.onPressed, null, this.selected) : box;
    }
}

