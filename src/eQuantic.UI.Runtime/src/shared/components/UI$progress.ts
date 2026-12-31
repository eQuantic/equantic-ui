import { Progress, RangeValue, VisualNode } from "../runtime-exports";

export function UI$progress(child: VisualNode, label: string = '', value: RangeValue | null = null, valueText: string | null = null, key: string | null = null) {
    return new Progress(child, label, value, valueText, { key: key });
}

