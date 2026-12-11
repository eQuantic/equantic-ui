import { SegmentedTheme, Stepper } from "../runtime-exports";

export function UI$stepper(value: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null) {
    return new Stepper(value, onChanged, style);
}

