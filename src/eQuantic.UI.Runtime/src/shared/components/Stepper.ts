import { $eq, $IconsValue, Box, BoxStyle, BuildContext, Icon, IconGlyph, PartStyle, Pressable, Row, SizeValue, StatelessComponent, StepperParts, Text } from "../runtime-exports";
import { ControlMetrics$corners } from "./ControlMetrics$corners";
import { ControlMetrics$labelType } from "./ControlMetrics$labelType";
import { ControlMetrics$recolours } from "./ControlMetrics$recolours";
import { ControlMetrics$segmented } from "./ControlMetrics$segmented";
import { ControlMetrics$sized } from "./ControlMetrics$sized";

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
        let [slot, size, height, look] = ControlMetrics$segmented(context, this.size, this.style);
        let parts = slot.stepper ?? new StepperParts();
        let button = parts.button ?? new PartStyle();
        let canDecrement = !this.disabled && (this.value - this.step | 0) >= this.min;
        let canIncrement = !this.disabled && (this.value + this.step | 0) <= this.max;
        let row = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center' });
        row.add(Stepper.arm(theme, button, 'minus', height, canDecrement, () => this.onChanged?.(this.value - this.step | 0), this.action('Decrease')));
        let reading = new Row(0, 'start', 'center', false, null, null, { height: SizeValue.fill, main: 'center', cross: 'center' });
        let value = parts.value ?? new PartStyle();
        let drawn = value.applyTo(new BoxStyle({ minWidth: height, height: SizeValue.fill }), theme, 'primary', this.disabled);
        let recolours = ControlMetrics$recolours(drawn);
        reading.add(new Text(`${$eq.text.format(this.value, null, undefined, undefined, 'int32')}${this.suffix}`, 'label', recolours ? null : drawn.foreground, 1, null, false, false, null, 0, false, false, null, null, null, { align: 'center', tabular: true, styleOverride: ControlMetrics$labelType(context, ControlMetrics$sized(context, size, value, this.style), size) }));
        row.add(new Box(recolours ? drawn : new BoxStyle({ ...drawn, foreground: null, content: null }), reading));
        row.add(Stepper.arm(theme, button, 'plus', height, canIncrement, () => this.onChanged?.(this.value + this.step | 0), this.action('Increase')));
        let frame = (parts.container ?? new PartStyle()).applyTo(new BoxStyle({ width: SizeValue.hug, height: height, cornerRadius: ControlMetrics$corners(context, look, size) }), theme, 'primary', this.disabled);
        return new Box(frame, row);
    }

    action(verb: string) {
        return this.label.length === 0 ? verb : `${verb} ${this.label}`;
    }

    static arm(theme: any, look: PartStyle, glyph: $IconsValue, height: number, enabled: boolean, onPressed: () => void, label: string) {
        let drawn = look.applyTo(new BoxStyle({ width: height, height: SizeValue.fill }), theme, 'primary', !enabled);
        let recolours = ControlMetrics$recolours(drawn);
        let centered = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center' });
        centered.add(new Icon(IconGlyph.fromIcons(glyph), drawn.content?.iconSize ?? 20, recolours ? null : drawn.foreground));
        let box = new Box(recolours ? drawn : new BoxStyle({ ...drawn, foreground: null, content: null }), centered);
        return new Pressable(box, enabled ? onPressed : null, { disabled: !enabled, label: label });
    }
}

