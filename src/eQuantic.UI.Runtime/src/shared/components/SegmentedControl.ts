import { $eq, $SizeVariantValue, Adjustable, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, Flexible, Motion, Pressable, Row, SegmentedTheme, SizeValue, StatelessComponent, Text, TransitionSpec, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$labelSize } from "./ControlMetrics$labelSize";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";
import { ControlMetrics$radius } from "./ControlMetrics$radius";

export class SegmentedControl extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.SegmentedControl';
    declare segments: string[];
    declare selectedIndex: number;
    declare onChanged: ((int: number) => void) | null;
    declare style: any;
    declare segmentBuilder: ((value: number) => VisualNode) | null;
    declare size: $SizeVariantValue;
    declare disabled: boolean;
    declare stretch: boolean;

    constructor(segments?: any, selectedIndex?: any, onChanged: any = null, style: any = null, segmentBuilder: any = null, stretch: any = true, size: any = 'medium', disabled: any = false, props?: any) {
        super();
        if (segments !== undefined) this.segments = segments;
        if (selectedIndex !== undefined) this.selectedIndex = selectedIndex;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (style !== undefined) this.style = style;
        if (segmentBuilder !== undefined) this.segmentBuilder = segmentBuilder;
        if (stretch !== undefined) this.stretch = stretch;
        if (size !== undefined) this.size = size;
        if (disabled !== undefined) this.disabled = disabled;
        if (this.selectedIndex === undefined) this.selectedIndex = 0;
        if (this.size === undefined) this.size = 'small';
        if (this.disabled === undefined) this.disabled = false;
        if (this.stretch === undefined) this.stretch = false;
        this.segments = segments;
        this.selectedIndex = selectedIndex;
        this.onChanged = onChanged;
        this.style = style;
        this.segmentBuilder = segmentBuilder;
        this.stretch = stretch;
        this.size = size;
        this.disabled = disabled;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = SegmentedTheme.merge(theme.segmented, this.style);
        let ladder = (slot?.controls ?? null);
        let height = ControlMetrics$height(context, this.size, ladder);
        let inset = slot?.inset ?? 3;
        let trackRadius = ControlMetrics$radius(context, this.size, ladder);
        let row = new Row(0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, cross: 'stretch' });
        for (let i = 0; i < $eq.collections.count(this.segments); i = i + 1 | 0) {
            let index = i;
            let selected = index === this.selectedIndex;
            let label = new Row(0, 'start', 'center', false, null, null, { width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, main: 'center', cross: 'center' });
            let builder: any; 
            if ((builder = this.segmentBuilder) != null) label.add(builder(index)); else label.add(new Text($eq.collections.item(this.segments, index), 'label', selected ? theme.textPrimary : theme.textSecondary, 1, null, false, false, null, 0, false, false, null, null, TransitionSpec.of(1, Motion.press), { styleOverride: theme.type('label').withSize(ControlMetrics$labelSize(context, this.size, ladder)) }));
            let segment = new Box(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, height: SizeValue.fill, padding: this.stretch ? new EdgeInsets() : EdgeInsets.symmetric(ControlMetrics$paddingX(context, this.size, ladder), 0), background: selected ? slot?.thumbFill ?? theme.surface : null, foreground: selected ? theme.textPrimary : theme.textSecondary, cornerRadius: new CornerRadii(Math.fround(trackRadius - inset)), elevation: selected ? slot?.thumbElevation ?? 1 : 0, transition: TransitionSpec.of(1 | 8, Motion.press) }), label);
            let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
            let press = new Pressable(($n1 = segment, $n2 = this.disabled || selected ? null : () => this.onChanged?.(index), $n3 = this.disabled, $n4 = $eq.collections.item(this.segments, index), $n1), $n2, $n4, selected, $n3, null, 'radio');
            row.add(this.stretch ? new Flexible(press, 1) : press);
        }
        let track = new Box(new BoxStyle({ width: this.stretch ? SizeValue.fill : SizeValue.hug, height: height, padding: EdgeInsets.all(inset), background: slot?.trackFill ?? theme.surfaceSubtle, cornerRadius: new CornerRadii(trackRadius), borderWidth: slot?.trackBorderWidth ?? 0, borderColor: slot?.trackBorderColor ?? theme.borderStrong, opacity: this.disabled ? theme.disabledOpacity : 1 }), row);
        if (this.disabled || this.onChanged == null || $eq.collections.count(this.segments) === 0) return track;
        let count = $eq.collections.count(this.segments);
        return new Adjustable(track, (direction: number) => this.onChanged!($eq.num.intRem((this.selectedIndex + direction | 0) + count | 0, count)), null, 'radiogroup');
    }
}

