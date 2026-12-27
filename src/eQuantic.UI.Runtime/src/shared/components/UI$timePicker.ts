import { InputTheme, VisualNode } from "../runtime-exports";
import { TimePicker } from "./TimePicker";
import { TimeOnly } from "../../utils/datetime";

export function UI$timePicker(selected: TimeOnly | null = null, onChanged: ((timeOnly: TimeOnly) => void) | null = null, stepMinutes: number = 30, min: TimeOnly | null = null, max: TimeOnly | null = null, title: VisualNode | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, disabled: boolean = false, key: string | null = null) {
    return new TimePicker(selected, onChanged, stepMinutes, min, max, title, style, semanticLabel, disabled, { key: key });
}

