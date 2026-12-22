import { SelectionControlsTheme, VisualNode } from "../runtime-exports";
import { Checkbox } from "./Checkbox";

export function UI$checkbox(checked: boolean, onChanged: (() => void) | null = null, title: VisualNode | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false, label: string | null = null, key: string | null = null) {
    return new Checkbox(checked, onChanged, title, style, { disabled: disabled, label: label, key: key });
}

