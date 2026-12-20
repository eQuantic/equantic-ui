import { SelectionControlsTheme, VisualNode } from "../runtime-exports";
import { RadioGroup } from "./RadioGroup";

export function UI$radioGroup(options: string[], selected: number, onChanged: ((int: number) => void) | null = null, title: VisualNode | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false, key: string | null = null) {
    return new RadioGroup(options, selected, onChanged, title, optionBuilder, style, { disabled: disabled, key: key });
}

