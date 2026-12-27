import { $eq, $SegmentedOverflowValue, $SizeVariantValue, Adjustable, Box, BoxStyle, BuildContext, EdgeInsets, Flexible, Icon, IconGlyph, PartStyle, Pressable, Row, SegmentedTheme, SizeValue, StatelessComponent, Text, VisualNode } from "../runtime-exports";
import { ControlMetrics$corners } from "./ControlMetrics$corners";
import { ControlMetrics$labelType } from "./ControlMetrics$labelType";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";
import { ControlMetrics$recolours } from "./ControlMetrics$recolours";
import { ControlMetrics$segmented } from "./ControlMetrics$segmented";
import { ControlMetrics$sized } from "./ControlMetrics$sized";

export class SegmentedControl extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.SegmentedControl';
    declare segments: string[];
    declare selectedIndex: number;
    declare onChanged: ((int: number) => void) | null;
    declare style: any;
    declare segmentBuilder: ((value: number) => VisualNode) | null;
    declare size: any;
    declare disabled: boolean;
    declare stretch: boolean;

    constructor(segments?: any, selectedIndex?: any, onChanged: any = null, style: any = null, segmentBuilder: any = null, props?: any) {
        super();
        if (segments !== undefined) this.segments = segments;
        if (selectedIndex !== undefined) this.selectedIndex = selectedIndex;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (style !== undefined) this.style = style;
        if (segmentBuilder !== undefined) this.segmentBuilder = segmentBuilder;
        if (this.selectedIndex === undefined) this.selectedIndex = 0;
        if (this.disabled === undefined) this.disabled = false;
        if (this.stretch === undefined) this.stretch = true;
        this.segments = segments;
        this.selectedIndex = selectedIndex;
        this.onChanged = onChanged;
        this.style = style;
        this.segmentBuilder = segmentBuilder;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let [slot, size, height, look] = ControlMetrics$segmented(context, this.size, this.style);
        let overflow: $SegmentedOverflowValue = slot.overflow ?? 'truncate';
        let trackLook = slot.track ?? new PartStyle();
        let track = trackLook.applyTo(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, maxWidth: this.stretch ? SizeValue.hug : SizeValue.fill, height: overflow === 'truncate' ? SizeValue.fromFloat(height) : SizeValue.hug, minHeight: overflow === 'truncate' ? 0 : height, cornerRadius: ControlMetrics$corners(context, look, size) }), theme, 'primary', this.disabled);
        let inner = Math.fround(height - track.padding.vertical);
        let row = new Row(slot.gap ?? 0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: overflow === 'truncate' ? SizeValue.fill : SizeValue.hug, cross: overflow === 'breakLabel' ? 'center' : 'stretch', wrap: overflow === 'wrap', runGap: slot.runGap });
        for (let i = 0; i < $eq.collections.count(this.segments); i = i + 1 | 0) {
            let index = i;
            let selected = index === this.selectedIndex;
            let part = this.segmentLook(context, slot, size, index, selected);
            let segment = part.applyTo(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, maxWidth: this.stretch ? SizeValue.hug : SizeValue.fill, height: overflow === 'truncate' ? SizeValue.fill : overflow === 'wrap' ? SizeValue.fromFloat(inner) : SizeValue.hug, minHeight: overflow === 'breakLabel' ? inner : 0, padding: this.stretch && overflow === 'truncate' ? new EdgeInsets() : EdgeInsets.symmetric(ControlMetrics$paddingX(context, size, slot.controls), 0), cornerRadius: track.cornerRadius.deflate(track.padding.start) }), theme, 'primary', this.disabled);
            let glyph: any; 
            let mark = (glyph = slot.selectedGlyph) != null ? SegmentedControl.mark(theme, slot.selectedMark, glyph, selected) : null;
            let content = this.content(context, segment, part, size, index, overflow, Math.fround(inner - segment.padding.vertical), mark);
            let press = new Pressable(new Box(segment, content), this.disabled || selected ? null : () => this.onChanged?.(index), { disabled: this.disabled, label: $eq.collections.item(this.segments, index), role: 'radio', selected: selected });
            row.add(new Flexible(press, this.stretch ? 1 : 0, 0, 1, overflow === 'wrap'));
        }
        let drawn = new Box(track, row);
        if (this.disabled || this.onChanged == null || $eq.collections.count(this.segments) === 0) return drawn;
        let count = $eq.collections.count(this.segments);
        return new Adjustable(drawn, (direction: number) => this.onChanged!($eq.num.intRem((this.selectedIndex + direction | 0) + count | 0, count)), null, 'radiogroup');
    }

    segmentLook(context: BuildContext, slot: SegmentedTheme, size: $SizeVariantValue, index: number, selected: boolean) {
        let place = $eq.collections.count(this.segments) === 1 ? slot.only : index === 0 ? slot.first : index === ($eq.collections.count(this.segments) - 1 | 0) ? slot.last : null;
        let part = PartStyle.merge(ControlMetrics$sized(context, size, slot.segment, this.style), place);
        if (selected) part = PartStyle.merge(part, slot.selected);
        return part ?? new PartStyle();
    }

    content(context: BuildContext, segment: BoxStyle, part: PartStyle, size: $SizeVariantValue, index: number, overflow: $SegmentedOverflowValue, room: number, mark: any) {
        let label = new Row(0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: overflow === 'breakLabel' ? SizeValue.hug : SizeValue.fill, main: 'center', cross: 'center' });
        if (overflow === 'breakLabel') label.add(new Box(new BoxStyle({ width: 0, height: room })));
        if (!(mark == null)) label.add(mark);
        let builder: any; 
        if ((builder = this.segmentBuilder) != null) {
            label.add(builder(index));
            return label;
        }
        let change: any; 
        label.add(new Text($eq.collections.item(this.segments, index), 'label', ControlMetrics$recolours(segment) ? null : segment.foreground, overflow === 'breakLabel' ? null : 1, overflow === 'breakLabel' ? 'start' : null, false, false, null, 0, false, false, null, null, (change = segment.transition) != null ? $eq.withPatch(change, { channels: change.channels & 1 }) : null, { styleOverride: ControlMetrics$labelType(context, part, size) }));
        return label;
    }

    static mark(theme: any, look: any, glyph: IconGlyph, selected: boolean) {
        let applied = (look ?? new PartStyle()).applyTo(new BoxStyle(), theme);
        let size = applied.content?.iconSize ?? 20;
        return new Box(new BoxStyle({ width: selected ? Math.fround(size + applied.padding.end) : 0, height: size, clip: true, transition: applied.transition }), new Icon(glyph, size, applied.foreground));
    }
}

