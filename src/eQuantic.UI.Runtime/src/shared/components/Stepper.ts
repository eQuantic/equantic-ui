import { $eq, $IconsValue, $SizeVariantValue, Border, Box, BoxStyle, BuildContext, Icon, IconGlyph, Pressable, Row, SegmentedTheme, SizeValue, StatelessComponent, Text } from "../runtime-exports";
import { ControlMetrics$container } from "./ControlMetrics$container";
import { ControlMetrics$corners } from "./ControlMetrics$corners";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$labelType } from "./ControlMetrics$labelType";

export class Stepper extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Stepper';
    declare value: number;
    declare onChanged: ((int: number) => void) | null;
    declare style: any;
    declare min: number;
    declare max: number;
    declare step: number;
    declare size: any;
    declare disabled: boolean;
    declare suffix: string;
    declare label: string;

    constructor(value?: any, onChanged: any = null, style: any = null, min: any = -2147483648, max: any = 2147483647, step: any = 1, size: any = null, disabled: any = false, suffix: any = '', label: any = '', props?: any) {
        super();
        if (value !== undefined) this.value = value;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (style !== undefined) this.style = style;
        if (min !== undefined) this.min = min;
        if (max !== undefined) this.max = max;
        if (step !== undefined) this.step = step;
        if (size !== undefined) this.size = size;
        if (disabled !== undefined) this.disabled = disabled;
        if (suffix !== undefined) this.suffix = suffix;
        if (label !== undefined) this.label = label;
        if (this.value === undefined) this.value = 0;
        if (this.min === undefined) this.min = 0;
        if (this.max === undefined) this.max = 0;
        if (this.step === undefined) this.step = 0;
        if (this.disabled === undefined) this.disabled = false;
        this.value = value;
        this.onChanged = onChanged;
        this.style = style;
        this.min = min;
        this.max = max;
        this.step = step;
        this.size = size;
        this.disabled = disabled;
        this.suffix = suffix;
        this.label = label;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = SegmentedTheme.merge(theme.segmented, this.style);
        let ladder = (slot?.controls ?? null);
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'medium', ladder);
        let height = ControlMetrics$height(context, size, ladder);
        let look = ControlMetrics$container(context, size, (theme.segmented?.controls ?? null), (this.style?.controls ?? null));
        let iconSize = slot?.iconSize ?? 20;
        let canDecrement = !this.disabled && (this.value - this.step | 0) >= this.min;
        let canIncrement = !this.disabled && (this.value + this.step | 0) <= this.max;
        let row = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center' });
        row.add(Stepper.arm(theme, 'minus', height, iconSize, canDecrement, () => this.onChanged?.(this.value - this.step | 0), this.action('Decrease')));
        let reading = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, main: 'center', cross: 'center' });
        reading.add(new Text(`${$eq.text.format(this.value, null, undefined, undefined, 'int32')}${this.suffix}`, 'label', this.disabled ? theme.textMuted : theme.textPrimary, 1, null, false, false, null, 0, false, false, null, null, null, { align: 'center', tabular: true, styleOverride: ControlMetrics$labelType(context, look, size) }));
        row.add(new Box(new BoxStyle({ minWidth: height, height: SizeValue.fill }), reading));
        row.add(Stepper.arm(theme, 'plus', height, iconSize, canIncrement, () => this.onChanged?.(this.value + this.step | 0), this.action('Increase')));
        return new Box(new BoxStyle({ width: SizeValue.hug, height: height, background: this.disabled ? theme.surfaceSubtle : theme.surface, cornerRadius: ControlMetrics$corners(context, look, size), border: new Border(slot?.borderWidth ?? 1, slot?.borderColor ?? theme.borderStrong), opacity: this.disabled ? theme.disabledOpacity : 1 }), row);
    }

    action(verb: string) {
        return this.label.length === 0 ? verb : `${verb} ${this.label}`;
    }

    static arm(theme: any, glyph: $IconsValue, height: number, iconSize: number, enabled: boolean, onPressed: () => void, label: string) {
        let centered = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center' });
        centered.add(new Icon(IconGlyph.fromIcons(glyph), iconSize, enabled ? theme.textPrimary : theme.textMuted));
        let box = new Box(new BoxStyle({ width: height, height: SizeValue.fill }), centered);
        return new Pressable(box, enabled ? onPressed : null, { disabled: !enabled, label: label });
    }
}

