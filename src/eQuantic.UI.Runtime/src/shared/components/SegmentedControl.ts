import { $eq, $SizeVariantValue, Adjustable, Border, Box, BoxStyle, Brush, BuildContext, EdgeInsets, Flexible, Motion, Pressable, Row, SegmentedTheme, SizeValue, StatelessComponent, Text, TransitionSpec, VisualNode } from "../runtime-exports";
import { ControlMetrics$container } from "./ControlMetrics$container";
import { ControlMetrics$corners } from "./ControlMetrics$corners";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$labelType } from "./ControlMetrics$labelType";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";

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
        let slot = SegmentedTheme.merge(theme.segmented, this.style);
        let ladder = (slot?.controls ?? null);
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'medium', ladder);
        let height = ControlMetrics$height(context, size, ladder);
        let inset = slot?.inset ?? 3;
        let look = ControlMetrics$container(context, size, (theme.segmented?.controls ?? null), (this.style?.controls ?? null));
        let trackCorners = ControlMetrics$corners(context, look, size);
        let labelType = ControlMetrics$labelType(context, look, size);
        let row = new Row(0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, cross: 'stretch' });
        for (let i = 0; i < $eq.collections.count(this.segments); i = i + 1 | 0) {
            let index = i;
            let selected = index === this.selectedIndex;
            let label = new Row(0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, main: 'center', cross: 'center' });
            let builder: any; 
            if ((builder = this.segmentBuilder) != null) label.add(builder(index)); else label.add(new Text($eq.collections.item(this.segments, index), 'label', selected ? theme.textPrimary : theme.textSecondary, 1, null, false, false, null, 0, false, false, null, null, TransitionSpec.of(1, Motion.press), { styleOverride: labelType }));
            let segment = new Box(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, padding: this.stretch ? new EdgeInsets() : EdgeInsets.symmetric(ControlMetrics$paddingX(context, size, ladder), 0), background: selected ? Brush.fromColorToken(slot?.thumbFill ?? theme.surface) : null, foreground: selected ? theme.textPrimary : theme.textSecondary, cornerRadius: trackCorners.deflate(inset), elevation: selected ? slot?.thumbElevation ?? 1 : 0, transition: TransitionSpec.of(1 | 8, Motion.press) }), label);
            let press = new Pressable(segment, this.disabled || selected ? null : () => this.onChanged?.(index), { disabled: this.disabled, label: $eq.collections.item(this.segments, index), role: 'radio', selected: selected });
            row.add(this.stretch ? new Flexible(press, 1) : press);
        }
        let track = new Box(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, height: height, padding: EdgeInsets.all(inset), background: slot?.trackFill ?? theme.surfaceSubtle, cornerRadius: trackCorners, border: new Border(slot?.trackBorderWidth ?? 0, slot?.trackBorderColor ?? theme.borderStrong), opacity: this.disabled ? theme.disabledOpacity : 1 }), row);
        if (this.disabled || this.onChanged == null || $eq.collections.count(this.segments) === 0) return track;
        let count = $eq.collections.count(this.segments);
        return new Adjustable(track, (direction: number) => this.onChanged!($eq.num.intRem((this.selectedIndex + direction | 0) + count | 0, count)), null, 'radiogroup');
    }
}

