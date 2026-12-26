import { $eq, $VariantValue, Adjustable, Box, BoxStyle, BuildContext, Column, Control, CornerRadii, Draggable, Flexible, PartStyle, Pressable, RangeValue, Row, SelectionControlsTheme, SizeValue, SliderTheme, StatelessComponent, VisualNode } from "../runtime-exports";

export class Slider extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Slider';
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
        let parts = SliderTheme.merge(SliderTheme.merge(SelectionControlsTheme.default.slider, (theme.selectionControls?.slider ?? null)), (this.style?.slider ?? null));
        let thumbStyle = parts?.handle ?? new PartStyle();
        let thumbLook = thumbStyle.applyTo(new BoxStyle(), theme, this.variant, this.disabled);
        let thumb = new Box(thumbLook);
        let row = new Row(parts?.handleGap ?? 0, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center' });
        row.add(new Flexible(this.trackHalf(theme, (parts?.activeTrack ?? null), null, true, () => this.onChanged?.(Math.max(this.min, Math.fround(this.value - step)))), Slider.weight(fraction)));
        row.add(thumb);
        row.add(new Flexible(this.trackHalf(theme, (parts?.inactiveTrack ?? null), (parts?.stop ?? null), false, () => this.onChanged?.(Math.min(this.max, Math.fround(this.value + step)))), Slider.weight(Math.fround(1 - fraction))));
        let surface = this.disabled ? row : new Draggable(row, null, 'horizontal', 0, 1, fraction, (f: number) => this.onChanged?.(this.quantize(Math.fround(this.min + Math.fround(f * span)), step)), true, false);
        let container = parts?.container ?? new PartStyle();
        let box = new Box(container.applyTo(new BoxStyle({ width: SizeValue.fill, minWidth: parts?.minWidth ?? 0, height: 48, opacity: this.disabled ? container.disabled?.opacity ?? theme.disabledOpacity : 1 }), theme, this.variant, this.disabled), surface);
        let control = this.disabled ? box : new Adjustable(box, (direction: number) => this.onChanged?.(this.quantize(Math.fround(this.value + Math.fround(Math.fround(direction) * step)), step)), announced, 'slider', this.valueText, 'horizontal', this.label);
        let reacts = !(thumbStyle.hover == null) || !(thumbStyle.focus == null) || !(thumbStyle.pressed == null);
        return reacts ? new Control(control, this.disabled) : control;
    }

    quantize(value: number, step: number) {
        return $eq.num.clamp(this.step > 0 ? Math.fround(this.min + Math.fround($eq.math.roundSingle(Math.fround(Math.fround(value - this.min) / step)) * step)) : value, this.min, this.max, 'single');
    }

    static weight(fraction: number) {
        return Math.max(1, $eq.num.saturate($eq.math.roundSingle(Math.fround(fraction * 1000))));
    }

    trackHalf(theme: any, look: any, stop: any, filled: boolean, onPressed: () => void) {
        let style = look ?? new PartStyle();
        let height: any; 
        let radius = Math.fround(((height = style.height) != null ? height.value : 0) / 2);
        let drawn = style.applyTo(new BoxStyle({ width: SizeValue.fill, cornerRadius: filled ? new CornerRadii(radius, 0, 0, radius) : new CornerRadii(0, radius, radius, 0) }), theme, this.variant, this.disabled);
        let mark: VisualNode | null = null;
        if (!(stop == null) && !stop.statesNothing()) {
            let end = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'end', cross: 'center' });
            end.add(new Box(stop.applyTo(new BoxStyle(), theme, this.variant, this.disabled)));
            mark = end;
        }
        let centered = new Column(0, 'start', 'stretch', false, null, null, { height: SizeValue.fill, main: 'center' });
        centered.add(new Box(drawn, mark));
        let target = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill }), centered);
        return this.disabled ? target : new Pressable(target, onPressed, { label: filled ? 'Decrease' : 'Increase' });
    }
}

