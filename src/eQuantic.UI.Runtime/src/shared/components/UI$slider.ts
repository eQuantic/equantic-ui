import { $VariantValue, SelectionControlsTheme } from "../runtime-exports";
import { Slider } from "./Slider";

export function UI$slider(value: number, onChanged: ((float: number) => void) | null = null, style: SelectionControlsTheme | null = null, min: number = 0, max: number = 1, step: number = 0, label: string = '', valueText: string | null = null, disabled: boolean = false, variant: $VariantValue = 'primary', key: string | null = null) {
    return new Slider(value, onChanged, style, { min: min, max: max, step: step, label: label, valueText: valueText, disabled: disabled, variant: variant, key: key });
}

