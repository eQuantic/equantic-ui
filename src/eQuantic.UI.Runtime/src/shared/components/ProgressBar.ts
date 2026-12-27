import { $VariantValue, Box, BoxStyle, BuildContext, CornerRadii, Flexible, LoopMotion, Progress, ProgressTheme, RangeValue, Row, SizeValue, Spacer, StatefulComponent, UiComponent } from "../runtime-exports";
import { clamp as $eq$num$clamp } from "../../utils/clamp";
import { saturate as $eq$num$saturate } from "../../utils/overflow";
import { roundSingle as $eq$math$roundSingle } from "../../utils/rounding";

export class ProgressBar extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.ProgressBar';
    static sweepFromX: number = -0.3499999940395355;
    static sweepToX: number = 1.0499999523162842;
    static sweepDurationMs: number = 1200;
    _snapNext: boolean = false;
    _prominent: boolean = false;
    _label: string = '';
    _valueText: any = null;
    declare value: any;
    declare variant: $VariantValue;
    declare style: any;

    get prominent() {
        return this._prominent;
    }

    set prominent(value) {
        this._prominent = value;
    }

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

    constructor(value: any = null, variant: any = 'primary', style: any = null, props?: any) {
        super();
        if (this.variant === undefined) this.variant = 'primary';
        this.value = value;
        this.variant = variant;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ProgressTheme.merge(theme.progress, this.style);
        let height = this.prominent ? slot?.prominentBarHeight ?? 8 : slot?.barHeight ?? 4;
        let ends = new CornerRadii(theme.shape(slot?.barShape ?? 'full'));
        let trackColor = slot?.trackColor ?? theme.surfaceSubtle;
        let value: any; 
        if ((value = this.value) != null) {
            let animate = !this._snapNext;
            this._snapNext = false;
            let clamped = $eq$num$clamp(value, 0, 1, 'single');
            let filledWeight = $eq$num$saturate($eq$math$roundSingle(Math.fround(clamped * 1000)));
            let track = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: height, background: trackColor, cornerRadius: ends });
            if (filledWeight > 0) {
                track.add(new Flexible(new Box(new BoxStyle({ height: height, background: theme.colors(this.variant).base, cornerRadius: ends })), filledWeight, 0, 1, { animateChanges: animate }));
            }
            if (filledWeight < 1000) {
                track.add(new Spacer(1000 - filledWeight | 0, { animateChanges: animate }));
            }
            return new Progress(track, { label: this.label, value: new RangeValue(Math.fround(Math.fround(filledWeight) / 1000), 0, 1), valueText: this.valueText });
        }
        let segment = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: height });
        segment.add(new Flexible(new Box(new BoxStyle({ height: height, background: theme.colors(this.variant).base, cornerRadius: ends })), 300));
        segment.add(new Spacer(700));
        return new Progress(new Box(new BoxStyle({ width: SizeValue.fill, height: height, background: trackColor, cornerRadius: ends, clip: true }), new LoopMotion(segment, 'slideX', ProgressBar.sweepFromX, ProgressBar.sweepToX, ProgressBar.sweepDurationMs)), { label: this.label, valueText: this.valueText });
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
        this._prominent = fresh.prominent;
    }
}

