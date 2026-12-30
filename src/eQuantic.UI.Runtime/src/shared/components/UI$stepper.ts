import { $SizeVariantValue, SegmentedTheme } from "../runtime-exports";
import { Stepper } from "./Stepper";

export function UI$stepper(value: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null, min: number = -2147483648, max: number = 2147483647, step: number = 1, size: $SizeVariantValue | null = null, disabled: boolean = false, suffix: string = '', label: string = '', key: string | null = null) {
    return new Stepper(value, onChanged, style, min, max, step, size, disabled, suffix, label, { key: key });
}

