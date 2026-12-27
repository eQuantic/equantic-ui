import { SelectionControlsTheme } from "../runtime-exports";

export function SelectionParts$layers<TRecord>(theme: any, style: SelectionControlsTheme | null, of$: (value: SelectionControlsTheme) => TRecord | null) {
    let slot = theme.selectionControls;
    let own = SelectionControlsTheme.default;
    return [(slot === own) ? null : of$(own), slot == null ? null : of$(slot), style == null ? null : of$(style)];
}

