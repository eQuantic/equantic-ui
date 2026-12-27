import { SelectionControlsTheme, VisualNode } from "../runtime-exports";
import { Checkbox } from "./Checkbox";

export function UI$checkbox(checked: boolean, onChanged: (() => void) | null = null, title: VisualNode | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false, label: string | null = null, error: boolean = false, indeterminate: boolean = false, key: string | null = null) {
    return new Checkbox(checked, onChanged, title, style, disabled, label, error, indeterminate, { key: key });
}

