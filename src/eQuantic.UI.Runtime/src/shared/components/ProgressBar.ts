import { $eq, Box, BoxStyle, BuildContext, CornerRadii, Curve, EdgeInsets, Flexible, LoopMotion, PartStyle, Positioned, Progress, ProgressParts, ProgressTheme, RangeValue, Row, SizeValue, $SizeVariantValue, Spacer, Stack, StatefulComponent, UiComponent, $VariantValue, VisualNode } from "../runtime-exports";

export class ProgressBar extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.ProgressBar';
    static sweepFromX: number = -0.3499999940395355;
    static sweepToX: number = 1.0499999523162842;
    _snapNext: boolean = false;
    _label: string = '';
    _valueText: any = null;
    declare value: any;
    declare variant: $VariantValue;
    declare style: any;
    declare size: any;

    get label() {
        return this._label;
    }

    set label(value) {
        this._label = value;
    }

    get valueText() {
        return this._valueText;
    }

    set valueText(value) {
        this._valueText = value;
    }

    constructor(value: any = null, variant: any = 'primary', style: any = null, size: any = null, props?: any) {
        super();
        if (this.variant === undefined) this.variant = 'primary';
        this.value = value;
        this.variant = variant;
        this.style = style;
        this.size = size;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ProgressTheme.merge(ProgressTheme.merge(ProgressTheme.default, theme.progress), this.style)!;
        let size: $SizeVariantValue = this.size ?? (slot.barSizes?.defaultSize ?? (theme.controls?.defaultSize ?? 'medium'));
        let parts = ProgressParts.merge(new ProgressParts({ track: slot.track, indicator: slot.indicator, stop: slot.stop }), (slot.barSizes?.of(size) ?? null))!;
        let trackLook = parts.track ?? new PartStyle();
        let track = trackLook.applyTo(new BoxStyle({ width: SizeValue.fill }), theme, this.variant);
        let indicator = (parts.indicator ?? new PartStyle()).applyTo(new BoxStyle({ height: track.height }), theme, this.variant);
        let value: any; 
        if ((value = this.value) != null) {
            let animate = !this._snapNext;
            this._snapNext = false;
            let clamped = $eq.num.clamp(value, 0, 1, 'single');
            let filledWeight = $eq.num.saturate($eq.math.roundSingle(Math.fround(clamped * 1000)));
            let remaining = slot.trackExtent === 'remaining';
            let boxed = !remaining && !$eq.equals(new BoxStyle({ ...track, width: SizeValue.hug, height: SizeValue.hug, background: null, cornerRadius: CornerRadii.zero }), new BoxStyle());
            let row = new Row(remaining ? slot.trackGap ?? 0 : 0, 'start', 'center', false, null, null, { width: boxed ? SizeValue.fill : track.width, height: boxed ? SizeValue.fill : track.height, background: boxed || remaining ? null : track.background, cornerRadius: boxed || remaining ? CornerRadii.zero : track.cornerRadius });
            if (filledWeight > 0) {
                row.add(new Flexible(new Box(indicator), filledWeight, 0, 1, false, { animateChanges: animate }));
            }
            if (filledWeight < 1000) {
                let rest = 1000 - filledWeight | 0;
                if (remaining) {
                    row.add(new Flexible(new Box(new BoxStyle({ ...track, width: SizeValue.hug, padding: new EdgeInsets() })), rest, 0, 1, false, { animateChanges: animate }));
                } else {
                    row.add(new Spacer(rest, { animateChanges: animate }));
                }
            }
            let bar: VisualNode = row;
            if (boxed) bar = new Box(track, row);
            let stop: any; 
            if ((stop = parts.stop) != null && !stop.statesNothing()) bar = ProgressBar.withStop(bar, stop.applyTo(new BoxStyle(), theme, this.variant), track);
            return new Progress(bar, { label: this.label, value: new RangeValue(Math.fround(Math.fround(filledWeight) / 1000), 0, 1), valueText: this.valueText });
        }
        let segment = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: track.height });
        segment.add(new Flexible(new Box(indicator), 300));
        segment.add(new Spacer(700));
        let sweep = $eq.nullable.value(slot.sweep!);
        return new Progress(new Box(new BoxStyle({ ...track, clip: true }), new LoopMotion(segment, 'slideX', ProgressBar.sweepFromX, ProgressBar.sweepToX, sweep.durationMs, $eq.equals(sweep.curve, Curve.linear) ? null : sweep.curve)), { label: this.label, valueText: this.valueText });
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof ProgressBar && (fresh = next, true)))) return;
        let incoming: any; let current: any; 
        this._snapNext = (incoming = fresh.value) != null && (current = this.value) != null && incoming < current;
        this.value = fresh.value;
        this.variant = fresh.variant;
        this.style = fresh.style;
        this._label = fresh.label;
        this._valueText = fresh.valueText;
        this.size = fresh.size;
    }

    static withStop(bar: VisualNode, stop: BoxStyle, track: BoxStyle) {
        let end = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: track.height, main: 'end', cross: 'center', padding: track.padding });
        end.add(new Box(stop));
        let stack = new Stack('topStart', { width: SizeValue.fill });
        stack.add(bar);
        stack.add(new Positioned(end, 0, 0, null, 0));
        return stack;
    }
}

