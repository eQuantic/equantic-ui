import { DateOnly } from "../../semantics/time";
import { CalendarTheme, InputTheme, VisualNode } from "../runtime-exports";
import { DatePicker } from "./DatePicker";
import { FocusNode } from "./FocusNode";

export function UI$datePicker(selected: DateOnly | null = null, onChanged: ((dateOnly: DateOnly) => void) | null = null, min: DateOnly | null = null, max: DateOnly | null = null, title: VisualNode | null = null, style: InputTheme | null = null, calendarStyle: CalendarTheme | null = null, firstDayOfWeek: string | null = null, semanticLabel: string | null = null, titleHidden: boolean = false, disabled: boolean = false, focusNode: FocusNode | null = null, autofocus: boolean = false, key: string | null = null) {
    return new DatePicker(selected, onChanged, min, max, title, style, calendarStyle, firstDayOfWeek, semanticLabel, titleHidden, disabled, focusNode, autofocus, { key: key });
}

