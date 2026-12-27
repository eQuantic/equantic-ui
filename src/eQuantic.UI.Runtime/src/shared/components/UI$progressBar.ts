import { $VariantValue, ProgressTheme } from "../runtime-exports";
import { ProgressBar } from "./ProgressBar";

export function UI$progressBar(value: number | null = null, variant: $VariantValue = 'primary', style: ProgressTheme | null = null, label: string = '', valueText: string | null = null, prominent: boolean = false, key: string | null = null) {
    return new ProgressBar(value, variant, style, { label: label, valueText: valueText, prominent: prominent, key: key });
}

