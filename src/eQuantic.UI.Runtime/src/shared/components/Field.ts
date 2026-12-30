import { $eq, $LabelPlacementValue, $SizeVariantValue, BorderCutout, Box, BoxStyle, BuildContext, Column, ContentStyle, Control, DescriptionPart, EdgeInsets, ExcludeSemantics, FieldParts, Flexible, InputTheme, LabelPart, LiveRegion, PartDiff, PartStyle, Positioned, Row, SizeValue, Spacer, Stack, StatelessComponent, StyleDiff, Text, Transform2D, VisualNode } from "../runtime-exports";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$laid } from "./ControlMetrics$laid";
import { TextInput } from "./TextInput";

export class Field extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Field';
    _childIsHint: boolean = false;
    _trailingDressed: boolean = false;
    _slotKind: ((value: InputTheme) => InputTheme | null) | null = null;
    declare child: VisualNode;
    declare title: any;
    declare helper: any;
    declare error: any;
    declare leading: any;
    declare trailing: any;
    declare prefix: any;
    declare suffix: any;
    declare placeholder: any;
    declare counter: any;
    declare populated: any;
    declare disabled: boolean;
    declare readOnly: boolean;
    declare titleHidden: boolean;
    declare size: any;
    declare style: any;
    declare titleNames: boolean;
    declare multiline: boolean;
    declare containerBuilder: ((value: VisualNode) => VisualNode) | null;

    get childIsHint() {
        return this._childIsHint;
    }

    set childIsHint(value) {
        this._childIsHint = value;
    }

    get trailingDressed() {
        return this._trailingDressed;
    }

    set trailingDressed(value) {
        this._trailingDressed = value;
    }

    get slotKind() {
        return this._slotKind;
    }

    set slotKind(value) {
        this._slotKind = value;
    }

    constructor(child?: any, title: any = null, helper: any = null, error: any = null, leading: any = null, trailing: any = null, prefix: any = null, suffix: any = null, placeholder: any = null, counter: any = null, populated: any = null, disabled: any = false, readOnly: any = false, titleHidden: any = false, size: any = null, style: any = null, titleNames: any = true, multiline: any = false, containerBuilder: any = null, props?: any) {
        super();
        if (this.disabled === undefined) this.disabled = false;
        if (this.readOnly === undefined) this.readOnly = false;
        if (this.titleHidden === undefined) this.titleHidden = false;
        if (this.titleNames === undefined) this.titleNames = false;
        if (this.multiline === undefined) this.multiline = false;
        this.child = child;
        this.title = title;
        this.helper = helper;
        this.error = error;
        this.leading = leading;
        this.trailing = trailing;
        this.prefix = prefix;
        this.suffix = suffix;
        this.placeholder = placeholder;
        this.counter = counter;
        this.populated = populated;
        this.disabled = disabled;
        this.readOnly = readOnly;
        this.titleHidden = titleHidden;
        this.size = TextInput.fieldSize(size);
        this.style = style;
        this.titleNames = titleNames;
        this.multiline = multiline;
        this.containerBuilder = containerBuilder;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let kind: any; let themed: any; let own: any; 
        let layers = (kind = this.slotKind) != null ? [InputTheme.default, theme.input, kind(InputTheme.default), (themed = theme.input) != null ? kind(themed) : null, this.style, (own = this.style) != null ? kind(own) : null] : [InputTheme.default, theme.input, this.style];
        let slot = InputTheme.default;
        for (const layer of layers) slot = InputTheme.merge(slot, layer)!;
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'large', slot.controls);
        if ((size === 'small' || size === 'xSmall')) size = 'medium';
        let error = TextInput.drawn(this.error);
        let parts = Field.layered(context, size, layers, (layer: InputTheme) => layer.rest, true);
        if (this.readOnly) parts = FieldParts.merge(parts, Field.layered(context, size, layers, (layer: InputTheme) => layer.readOnly, false))!;
        if (!(error == null)) parts = FieldParts.merge(parts, Field.layered(context, size, layers, (layer: InputTheme) => layer.error, false))!;
        let placement: $LabelPlacementValue = slot.labelPlacement ?? 'above';
        let title = this.titleHidden ? null : TextInput.drawn(this.title);
        let moves = !(title == null) && placement !== 'above';
        let rests = moves && slot.labelAlwaysRaised !== true;
        let container = parts.container ?? new PartStyle();
        let padding = container.padding ?? EdgeInsets.zero;
        let unlabelled: any; 
        if (!moves && placement !== 'above' && (unlabelled = slot.unlabelledPadding) != null) padding = unlabelled;
        let several: any; 
        if (this.multiline && (several = slot.multilinePadding) != null) padding = several;
        let gap = Field.gapOf(size, layers) ?? 10;
        let box = container.applyTo(new BoxStyle({ width: SizeValue.fill, height: ControlMetrics$height(context, size, slot.controls) }), theme, 'primary', this.disabled);
        let height = box.height.kind === 'fixed' ? box.height.value : ControlMetrics$height(context, size, slot.controls);
        let floor = placement !== 'above' || this.multiline;
        let row = new Row(gap, 'start', 'center', false, null, null, { height: floor ? SizeValue.hug : SizeValue.fill, cross: 'center' });
        let leading: any; 
        if ((leading = this.leading) != null) row.add(this.dressed(theme, parts.leading, leading));
        let control = this.controlBox(theme, parts, rests);
        if (moves) {
            let line = new Row(gap, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center' });
            let before: any; 
            if ((before = this.prefix) != null) line.add(this.affix(theme, parts.prefix, before, rests));
            line.add(new Flexible(control, 1));
            let after: any; 
            if ((after = this.suffix) != null) line.add(this.affix(theme, parts.suffix, after, rests));
            let content = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
            let label = parts.label ?? new PartStyle();
            if (placement === 'inside') content.add(this.raisedLine(theme, label));
            content.add(line);
            let travel = this.held(height, padding);
            travel.add(this.labelSlot(context, slot, parts, label, title!, placement, padding, rests));
            travel.add(content);
            row.add(new Flexible(travel, 1));
        } else {
            let held: VisualNode = control;
            if (floor) {
                let strut = this.held(height, padding);
                strut.add(control);
                held = strut;
            }
            let before: any; 
            if ((before = this.prefix) != null) row.add(this.affix(theme, parts.prefix, before, rests));
            row.add(new Flexible(held, 1));
            let after: any; 
            if ((after = this.suffix) != null) row.add(this.affix(theme, parts.suffix, after, rests));
        }
        let trailing: any; 
        if ((trailing = this.trailing) != null) row.add(this.trailingDressed ? trailing : this.dressed(theme, parts.trailing, trailing));
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: box.width });
        if (!(title == null) && placement === 'above') {
            let label = parts.label ?? new PartStyle();
            let populated: any; 
            if ((populated = label.populated) != null) label = new PartStyle({ ...label, populated: new PartDiff({ ...populated, role: null, type: null }) });
            let drawn = new Box(Field.spaced(this.look(theme, label), 0, slot.labelGap ?? 0), title);
            column.add(this.titleNames ? new LabelPart(drawn) : drawn);
        }
        let surface = this.surface(theme, parts, box, floor, height, padding, placement, rests, moves, row);
        let wrap: any; 
        column.add((wrap = this.containerBuilder) != null ? wrap(surface) : surface);
        let below: any; 
        if ((below = this.supporting(theme, slot, parts, error)) != null) column.add(below);
        return new Control(column, this.disabled, this.populated);
    }

    static layered(context: BuildContext, size: $SizeVariantValue, layers: (InputTheme | null)[], set: (value: InputTheme) => FieldParts | null, sized: boolean) {
        let parts = new FieldParts();
        for (const layer of layers) {
            if (layer == null) continue;
            let beneath = (parts.container?.padding ?? null);
            parts = FieldParts.merge(parts, set(layer))!;
            if (sized) parts = Field.sized(context, size, parts, layer, beneath);
            let wide: any; let outlined: any; 
            if ((wide = (layer.controls?.outlineWidth?.of(size) ?? null)) != null && (outlined = parts.container) != null) parts = new FieldParts({ ...parts, container: outlined.withOutlineWidth(wide) });
        }
        return parts;
    }

    static sized(context: BuildContext, size: $SizeVariantValue, parts: FieldParts, layer: InputTheme, beneath: any) {
        let look = ControlMetrics$laid(context, size, layer.controls, null);
        let container = PartStyle.merge(parts.container, look);
        let side: any; 
        if ((side = (layer.controls?.paddingX?.of(size, context.density) ?? null)) != null && ((container?.padding ?? null) == null || $eq.equals(container.padding, beneath))) {
            let stated = container?.padding ?? EdgeInsets.zero;
            container = PartStyle.merge(container, new PartStyle({ padding: new EdgeInsets(side, stated.top, side, stated.bottom) }));
        }
        parts = new FieldParts({ ...parts, container: container });
        if (look == null) return parts;
        let words = new PartStyle({ role: look.role, type: look.type, populated: Field.lettered(look.populated), disabled: Field.lettered(look.disabled) });
        let glyphs = new PartStyle({ iconSize: look.iconSize });
        return new FieldParts({ ...parts, input: PartStyle.merge(parts.input, words), placeholder: PartStyle.merge(parts.placeholder, words), prefix: PartStyle.merge(parts.prefix, words), suffix: PartStyle.merge(parts.suffix, words), leading: PartStyle.merge(parts.leading, glyphs), trailing: PartStyle.merge(parts.trailing, glyphs) });
    }

    static lettered(state: any) {
        return state == null || state.role == null && state.type == null ? null : new PartDiff({ role: state.role, type: state.type });
    }

    static gapOf(size: $SizeVariantValue, layers: (InputTheme | null)[]) {
        let gap: number | null = null;
        for (const layer of layers) {
            if (layer == null) continue;
            let own: any; 
            gap = (own = layer.gap) != null && own !== gap ? own : layer.controls?.gap?.of(size) ?? gap;
        }
        return gap;
    }

    held(height: number, padding: EdgeInsets) {
        let held = new Stack(this.multiline ? 'topStart' : 'centerStart', { width: SizeValue.fill });
        held.add(new Box(new BoxStyle({ height: Math.max(0, Math.fround(height - padding.vertical)) })));
        return held;
    }

    controlBox(theme: any, parts: FieldParts, rests: boolean) {
        let style = new BoxStyle({ ...this.look(theme, this.childIsHint ? parts.placeholder : parts.input), width: SizeValue.fill });
        if (!this.multiline) style = Field.oneLine(style);
        if (this.childIsHint && rests) style = Field.hiddenAtRest(style);
        let placeholder: any; 
        if (!((placeholder = this.placeholder) != null)) return new Box(style, this.child);
        let hint = new BoxStyle({ ...this.look(theme, parts.placeholder), width: SizeValue.fill });
        if (!this.multiline) hint = Field.oneLine(hint);
        if (rests) hint = Field.hiddenAtRest(hint);
        let shown = new Box(new BoxStyle({ width: SizeValue.fill, populated: new StyleDiff({ opacity: 0 }) }), new Box(hint, placeholder));
        let stack = new Stack('topStart', { width: SizeValue.fill });
        stack.add(new Positioned(new ExcludeSemantics(shown), 0, 0, 0, 0));
        stack.add(this.child);
        return new Box(style, stack);
    }

    labelSlot(context: BuildContext, slot: InputTheme, parts: FieldParts, label: PartStyle, title: VisualNode, placement: $LabelPlacementValue, padding: EdgeInsets, rests: boolean) {
        let theme = context.theme;
        let cutout = placement === 'cutout';
        let past = cutout && !(this.leading == null) ? Math.fround((parts.leading?.iconSize ?? 20) + (slot.gap ?? 10)) : 0;
        let back = context.textDirection === 'rightToLeft' ? -past : past;
        let raisedType = label.populated;
        let look = new PartStyle({ ...label, focus: PartDiff.merge(raisedType, label.focus) });
        if (!rests) look = new PartStyle({ ...look, role: raisedType?.role ?? look.role, type: raisedType?.type ?? look.type });
        let raised = cutout ? Transform2D.fractionalTranslate(0, -0.5) : Transform2D.translate(0, 0);
        let resting = this.multiline ? Transform2D.translate(back, cutout ? padding.top : 0) : Transform2D.translate(back, 0).withFractionalTranslate(0, -0.5);
        let drawn = new BoxStyle({ ...Field.oneLine(this.look(theme, look)), width: SizeValue.fill });
        drawn = Field.travels(drawn, rests, resting, raised);
        let text = cutout ? new BorderCutout(title, slot.cutoutPadding ?? 0) : title;
        let named: VisualNode = new Box(drawn, text);
        if (this.titleNames) named = new LabelPart(named);
        let travel = new BoxStyle({ width: SizeValue.fill, transition: drawn.transition });
        let travels = this.multiline && cutout ? Transform2D.translate(0, 0) : Transform2D.fractionalTranslate(0, 0.5);
        travel = Field.travels(travel, rests, travels, Transform2D.translate(0, 0));
        if (this.multiline) {
            let line = new Stack('topStart', { width: SizeValue.fill });
            line.add(this.raisedLine(theme, label));
            line.add(new Positioned(named, 0, 0, null, 0));
            return new Positioned(new Box(travel, line), cutout ? -padding.top : 0, 0, null, -past);
        }
        let $n8: any; let $n9: any; let $n10: any; let $n11: any; 
        return new Positioned(($n8 = new Box(new BoxStyle({ ...travel, height: SizeValue.fill }), named), $n9 = cutout ? -padding.top : 0, $n10 = -past, $n11 = cutout ? -padding.bottom : Math.fround(padding.top - padding.bottom), $n8), $n9, 0, $n11, $n10);
    }

    raisedLine(theme: any, label: PartStyle) {
        let raised = new PartStyle({ role: label.populated?.role ?? label.role, type: label.populated?.type ?? label.type });
        return new Box(this.look(theme, raised), new Text('\u00A0', null, null, null, null, false, false, null, 0, false, true));
    }

    surface(theme: any, parts: FieldParts, box: BoxStyle, floor: boolean, height: number, padding: EdgeInsets, placement: $LabelPlacementValue, rests: boolean, moves: boolean, row: Row) {
        let style = new BoxStyle({ ...box, width: SizeValue.fill, padding: padding });
        if (floor) style = new BoxStyle({ ...style, height: SizeValue.hug, minHeight: height });
        if (moves && placement === 'cutout') style = Field.cutOut(style, rests);
        let content: VisualNode = row;
        let indicator: any; 
        if ((indicator = parts.indicator) != null && !indicator.statesNothing()) {
            let line = new BoxStyle({ ...this.look(theme, indicator), width: SizeValue.fill, height: SizeValue.fill });
            let under = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
            let $n14: any; let $n15: any; let $n16: any; let $n17: any; let $n18: any; 
            under.add(new Positioned(($n14 = new Box(line), $n15 = -padding.top, $n16 = -padding.start, $n17 = -padding.end, $n18 = -padding.bottom, $n14), $n15, $n17, $n18, $n16));
            under.add(row);
            content = under;
        }
        return new Box(style, content);
    }

    supporting(theme: any, slot: InputTheme, parts: FieldParts, error: any) {
        let text = error ?? this.helper;
        if (text == null && this.counter == null) return null;
        let top = slot.supportingGap ?? 0;
        let described: VisualNode | null = text == null ? null : new DescriptionPart(new LiveRegion(new Box(Field.oneLine(Field.spaced(this.look(theme, parts.supporting), top)), text)));
        let counter: any; 
        if (!((counter = this.counter) != null)) return described;
        let line = new Row(slot.gap ?? 10, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'start' });
        line.add(new Flexible(described ?? new Spacer(), 1));
        line.add(new Box(Field.oneLine(Field.spaced(this.look(theme, parts.counter), top)), counter));
        return line;
    }

    look(theme: any, part: any) {
        return part == null ? new BoxStyle() : part.applyTo(new BoxStyle(), theme, 'primary', this.disabled);
    }

    dressed(theme: any, part: any, content: VisualNode) {
        return part == null || part.statesNothing() ? content : new Box(this.look(theme, part), content);
    }

    affix(theme: any, part: any, content: VisualNode, rests: boolean) {
        let style = Field.oneLine(this.look(theme, part));
        return new Box(rests ? Field.hiddenAtRest(style) : style, content);
    }

    static spaced(style: BoxStyle, top: number = 0, bottom: number = 0) {
        let own = style.padding;
        return new BoxStyle({ ...style, padding: new EdgeInsets(own.start, Math.fround(own.top + top), own.end, Math.fround(own.bottom + bottom)) });
    }

    static oneLine(style: BoxStyle) {
        return new BoxStyle({ ...style, content: ContentStyle.merge(style.content, new ContentStyle({ maxLines: 1 })) });
    }

    static hiddenAtRest(style: BoxStyle) {
        return new BoxStyle({ ...style, opacity: 0, populated: new StyleDiff({ ...(style.populated ?? new StyleDiff()), opacity: style.opacity ?? 1 }), focus: new StyleDiff({ ...(style.focus ?? new StyleDiff()), opacity: style.opacity ?? 1 }) });
    }

    static travels(style: BoxStyle, rests: boolean, resting: Transform2D, raised: Transform2D) {
        if (!rests) return new BoxStyle({ ...style, transform: raised });
        return new BoxStyle({ ...style, transform: resting, populated: new StyleDiff({ ...(style.populated ?? new StyleDiff()), transform: raised }), focus: new StyleDiff({ ...(style.focus ?? new StyleDiff()), transform: raised }) });
    }

    static cutOut(style: BoxStyle, rests: boolean) {
        if (!rests) return new BoxStyle({ ...style, border: $eq.withPatch(style.border, { cutout: true }) });
        let focused = style.focus?.border ?? style.border;
        let populated = style.populated?.border ?? style.border;
        return new BoxStyle({ ...style, populated: new StyleDiff({ ...(style.populated ?? new StyleDiff()), border: $eq.withPatch(populated, { cutout: true }) }), focus: new StyleDiff({ ...(style.focus ?? new StyleDiff()), border: $eq.withPatch(focused, { cutout: true }) }) });
    }
}

