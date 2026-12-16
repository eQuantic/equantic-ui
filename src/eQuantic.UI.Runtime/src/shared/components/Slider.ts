import { $eq, $VariantValue, Adjustable, Box, BoxStyle, BuildContext, ColorToken, Column, CornerRadii, Draggable, Flexible, Motion, Pressable, RangeValue, Row, SelectionControlsTheme, SizeValue, StatelessComponent, TransitionSpec } from "../runtime-exports";

export class Slider extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Slider';
    static trackHeight: number = 4;
    static thumbSize: number = 24;
    static thumbBorder: number = 1;
    declare value: number;
    declare onChanged: ((float: number) => void) | null;
    declare min: number;
    declare max: number;
    declare step: number;
    declare disabled: boolean;
    declare variant: $VariantValue;
    declare label: string;
    declare valueText: any;
    declare style: any;

    constructor(value?: any, onChanged: any = null, style: any = null, props?: any) {
        super();
        if (value !== undefined) this.value = value;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (style !== undefined) this.style = style;
        if (this.value === undefined) this.value = 0;
        if (this.min === undefined) this.min = 0;
        if (this.max === undefined) this.max = 1;
        if (this.step === undefined) this.step = 0;
        if (this.disabled === undefined) this.disabled = false;
        if (this.variant === undefined) this.variant = 'primary';
        if (this.label === undefined) this.label = '';
        this.value = value;
        this.onChanged = onChanged;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let span = Math.fround(this.max - this.min);
        let fraction = span <= 0 ? 0 : $eq.num.clamp(Math.fround(Math.fround(this.value - this.min) / span), 0, 1, 'single');
        let announced = span <= 0 ? new RangeValue(this.min, this.min, this.min) : new RangeValue($eq.num.clamp(this.value, this.min, this.max, 'single'), this.min, this.max);
        let step = this.step > 0 ? this.step : Math.fround(span / 10);
        let accent = theme.colors(this.variant).base;
        let fill = this.disabled ? theme.borderStrong : accent;
        let slot = SelectionControlsTheme.merge(theme.selectionControls, this.style);
        let thumbSize = slot?.sliderThumbSize ?? Slider.thumbSize;
        let trackHeight = slot?.sliderTrackHeight ?? Slider.trackHeight;
        let thumb = new Box(new BoxStyle({ width: thumbSize, height: thumbSize, background: slot?.thumbFill ?? theme.surface, cornerRadius: new CornerRadii(theme.shape('full')), borderWidth: slot?.sliderThumbBorder ?? Slider.thumbBorder, borderColor: slot?.sliderThumbBorderColor ?? theme.border, elevation: slot?.sliderThumbElevation ?? 2, transition: TransitionSpec.of(1, Motion.press) }));
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center' });
        row.add(new Flexible(Slider.trackHalf(fill, trackHeight, true, !this.disabled, () => this.onChanged?.(Math.max(this.min, Math.fround(this.value - step)))), Slider.weight(fraction)));
        row.add(thumb);
        row.add(new Flexible(Slider.trackHalf(slot?.sliderRestTrack ?? theme.surfaceSubtle, trackHeight, false, !this.disabled, () => this.onChanged?.(Math.min(this.max, Math.fround(this.value + step)))), Slider.weight(Math.fround(1 - fraction))));
        let surface = this.disabled ? row : new Draggable(row, null, 'horizontal', 0, 1, fraction, (f: number) => this.onChanged?.(this.quantize(Math.fround(this.min + Math.fround(f * span)), step)), true, false);
        let box = new Box(new BoxStyle({ width: SizeValue.fill, minWidth: slot?.sliderMinWidth ?? 120, height: 48, opacity: this.disabled ? theme.disabledOpacity : 1 }), surface);
        let $n4: any; let $n5: any; let $n6: any; let $n7: any; 
        return this.disabled ? box : new Adjustable(($n4 = box, $n5 = this.label, $n6 = announced, $n7 = this.valueText, $n4), (direction: number) => this.onChanged?.(this.quantize(Math.fround(this.value + Math.fround(Math.fround(direction) * step)), step)), $n6, 'slider', $n7, 'horizontal', $n5);
    }

    quantize(value: number, step: number) {
        return $eq.num.clamp(this.step > 0 ? Math.fround(this.min + Math.fround($eq.math.roundSingle(Math.fround(Math.fround(value - this.min) / step)) * step)) : value, this.min, this.max, 'single');
    }

    static weight(fraction: number) {
        return Math.max(1, $eq.num.saturate($eq.math.roundSingle(Math.fround(fraction * 1000))));
    }

    static trackHalf(color: ColorToken, trackHeight: number, filled: boolean, enabled: boolean, onPressed: () => void) {
        let bar = new Box(new BoxStyle({ width: SizeValue.fill, height: trackHeight, background: color, cornerRadius: filled ? new CornerRadii(Math.fround(trackHeight / 2), 0, 0, Math.fround(trackHeight / 2)) : new CornerRadii(0, Math.fround(trackHeight / 2), Math.fround(trackHeight / 2), 0), transition: TransitionSpec.of(1, Motion.press) }));
        let centered = new Column(0, 'start', 'stretch', false, null, null, { height: SizeValue.fill, main: 'center' });
        centered.add(bar);
        let target = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }), centered);
        return enabled ? new Pressable(target, onPressed, { label: filled ? 'Decrease' : 'Increase' }) : target;
    }
}

