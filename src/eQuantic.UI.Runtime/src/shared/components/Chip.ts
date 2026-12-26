import { $ChipKindValue, $VariantValue, Box, BoxStyle, BuildContext, ChipTheme, ContentStyle, EdgeInsets, Icon, IconGlyph, PartStyle, Pressable, Row, SizeValue, StatelessComponent, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { SdkStrings } from "./SdkStrings";

export class Chip extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Chip';
    declare child: VisualNode;
    declare avatar: any;
    declare kind: $ChipKindValue;
    declare selected: boolean;
    declare onPressed: (() => void) | null;
    declare onRemove: (() => void) | null;
    declare disabled: boolean;
    declare variant: $VariantValue;
    declare style: any;

    constructor(child?: any, kind: any = 'filter', selected: any = false, onPressed: any = null, onRemove: any = null, avatar: any = null, style: any = null, disabled: any = false, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (kind !== undefined) this.kind = kind;
        if (selected !== undefined) this.selected = selected;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (onRemove !== undefined) this.onRemove = onRemove;
        if (avatar !== undefined) this.avatar = avatar;
        if (style !== undefined) this.style = style;
        if (disabled !== undefined) this.disabled = disabled;
        if (this.kind === undefined) this.kind = 'filter';
        if (this.selected === undefined) this.selected = false;
        if (this.disabled === undefined) this.disabled = false;
        if (this.variant === undefined) this.variant = 'secondary';
        this.child = child;
        this.avatar = avatar;
        this.kind = kind;
        this.selected = selected;
        this.onPressed = onPressed;
        this.onRemove = onRemove;
        this.style = style;
        this.disabled = disabled;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = theme.chip;
        let own = ChipTheme.default;
        let floor = (slot === own) ? null : own;
        let compact = context.density === 'compact';
        let laid = this.rest(floor, null, compact);
        laid = this.rest(slot, laid, compact);
        laid = this.rest(this.style, laid, compact);
        let lead = PartStyle.merge(PartStyle.merge((floor?.icon?.of(this.kind) ?? null), (slot?.icon?.of(this.kind) ?? null)), (this.style?.icon?.of(this.kind) ?? null));
        if (this.selected) {
            laid = PartStyle.merge(laid, (floor?.selected?.of(this.kind) ?? null));
            laid = PartStyle.merge(laid, (slot?.selected?.of(this.kind) ?? null));
            laid = PartStyle.merge(laid, (this.style?.selected?.of(this.kind) ?? null));
            lead = PartStyle.merge(lead, (floor?.selectedIcon?.of(this.kind) ?? null));
            lead = PartStyle.merge(lead, (slot?.selectedIcon?.of(this.kind) ?? null));
            lead = PartStyle.merge(lead, (this.style?.selectedIcon?.of(this.kind) ?? null));
        }
        let toggles = this.kind === 'filter';
        let checks = toggles && this.selected;
        let leads = checks || !(this.avatar == null);
        let removable = this.kind === 'input' && this.onRemove != null;
        if (leads) laid = this.sided(laid, (floor?.withLeading ?? null), (slot?.withLeading ?? null), (this.style?.withLeading ?? null), true);
        if (removable) laid = this.sided(laid, (floor?.withRemove ?? null), (slot?.withRemove ?? null), (this.style?.withRemove ?? null), false);
        let pressable = toggles && this.onPressed != null;
        let drawn = (laid ?? new PartStyle()).applyTo(new BoxStyle({ height: ControlMetrics$height(context, 'small'), content: new ContentStyle({ maxLines: 1 }) }), theme, this.variant, this.disabled);
        if (!pressable) drawn = new BoxStyle({ ...drawn, hover: null, focus: null, pressed: null });
        let content = new Row(this.style?.gap ?? (slot?.gap ?? (own.gap ?? 0)), 'start', 'center', false, null, null, { main: 'center', height: SizeValue.fill });
        let looked = lead ?? new PartStyle();
        if (!pressable) looked = new PartStyle({ ...looked, hover: null, focus: null, pressed: null });
        let leading = checks ? new Icon(IconGlyph.fromIcons('check'), (drawn.content?.iconSize ?? null), looked.statesNothing() ? drawn.foreground : null) : this.avatar;
        if (!(leading == null)) content.add(looked.statesNothing() ? leading : new Box(looked.applyTo(new BoxStyle(), theme, this.variant, this.disabled), leading));
        let announced = this.disabled && !pressable && this.kind !== 'tag';
        content.add(announced && removable ? new Pressable(this.child, null, { disabled: true }) : this.child);
        if (removable) content.add(this.removal(theme, (floor?.remove ?? null), (slot?.remove ?? null)));
        let box = new Box(drawn, content);
        return pressable || announced && !removable ? new Pressable(box, this.disabled ? null : this.onPressed, { selected: toggles ? this.selected : null, disabled: this.disabled }) : box;
    }

    rest(layer: any, under: any, compact: boolean) {
        let look = PartStyle.merge(under, (layer?.container?.of(this.kind) ?? null));
        return compact ? PartStyle.merge(look, (layer?.compactContainer?.of(this.kind) ?? null)) : look;
    }

    sided(under: any, floor: any, slot: any, own: any, start: boolean) {
        let look = PartStyle.merge(PartStyle.merge((floor?.of(this.kind) ?? null), (slot?.of(this.kind) ?? null)), (own?.of(this.kind) ?? null));
        if (look == null) return under;
        let laid = PartStyle.merge(under, new PartStyle({ ...look, padding: null })) ?? new PartStyle();
        let inset: any; 
        if (!((inset = look.padding) != null)) return laid;
        let around = laid.padding ?? EdgeInsets.zero;
        return new PartStyle({ ...laid, padding: new EdgeInsets(start ? inset.start : around.start, around.top, start ? around.end : inset.end, around.bottom) });
    }

    removal(theme: any, floor: any, slot: any) {
        let look = PartStyle.merge(PartStyle.merge(floor, slot), (this.style?.remove ?? null)) ?? new PartStyle();
        let onlyInk = (new PartStyle({ ...look, foreground: null, iconSize: null })).statesNothing();
        let ink = this.disabled ? null : (look.foreground?.resolve(theme, this.variant) ?? null);
        let glyph = onlyInk ? new Icon(IconGlyph.fromIcons('close'), look.iconSize, ink) : new Box(look.applyTo(new BoxStyle(), theme, this.variant, this.disabled), new Icon(IconGlyph.fromIcons('close'), look.iconSize));
        return new Pressable(glyph, this.disabled ? null : this.onRemove, { label: SdkStrings.remove, disabled: this.disabled });
    }
}

