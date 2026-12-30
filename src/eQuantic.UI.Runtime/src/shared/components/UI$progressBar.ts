import { $SizeVariantValue, $VariantValue, ProgressTheme } from "../runtime-exports";
import { ProgressBar } from "./ProgressBar";

export function UI$progressBar(value: number | null = null, variant: $VariantValue = 'primary', style: ProgressTheme | null = null, label: string = '', valueText: string | null = null, size: $SizeVariantValue | null = null, key: string | null = null) {
    return new ProgressBar(value, variant, style, size, { label: label, valueText: valueText, key: key });
}

