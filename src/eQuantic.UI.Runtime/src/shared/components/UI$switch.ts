import { SelectionControlsTheme } from "../runtime-exports";
import { Switch } from "./Switch";

export function UI$switch(on: boolean, onChanged: (() => void) | null = null, style: SelectionControlsTheme | null = null, label: string | null = null, disabled: boolean = false) {
    return new Switch(on, onChanged, style, { label: label, disabled: disabled });
}

