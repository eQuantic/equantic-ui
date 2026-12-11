import { SegmentedTheme } from "../runtime-exports";
import { Stepper } from "./Stepper";

export function UI$stepper(value: number, onChanged: ((int: number) => void) | null = null, style: SegmentedTheme | null = null) {
    return new Stepper(value, onChanged, style);
}

