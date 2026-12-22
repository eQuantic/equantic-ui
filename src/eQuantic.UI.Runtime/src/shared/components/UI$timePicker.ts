import { InputTheme, TimeOnly, VisualNode } from "../runtime-exports";
import { TimePicker } from "./TimePicker";

export function UI$timePicker(selected: TimeOnly | null = null, onChanged: ((timeOnly: TimeOnly) => void) | null = null, stepMinutes: number = 30, min: TimeOnly | null = null, max: TimeOnly | null = null, title: VisualNode | null = null, style: InputTheme | null = null, semanticLabel: string | null = null, key: string | null = null) {
    return new TimePicker(selected, onChanged, stepMinutes, min, max, title, style, semanticLabel, { key: key });
}

