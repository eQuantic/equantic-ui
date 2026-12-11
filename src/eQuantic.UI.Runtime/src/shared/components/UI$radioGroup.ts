import { RadioGroup, SelectionControlsTheme, VisualNode } from "../runtime-exports";

export function UI$radioGroup(options: string[], selected: number, onChanged: ((int: number) => void) | null = null, title: VisualNode | null = null, optionBuilder: ((value: number) => VisualNode) | null = null, style: SelectionControlsTheme | null = null, disabled: boolean = false) {
    return new RadioGroup(options, selected, onChanged, title, optionBuilder, style, { disabled: disabled });
}

