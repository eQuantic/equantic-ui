import { CalendarTheme } from "../runtime-exports";
import { Calendar } from "./Calendar";
import { DateOnly } from "../../utils/datetime";

export function UI$calendar(selected: DateOnly | null = null, onChanged: ((dateOnly: DateOnly) => void) | null = null, min: DateOnly | null = null, max: DateOnly | null = null, style: CalendarTheme | null = null, firstDayOfWeek: string | null = null, label: string | null = null, key: string | null = null) {
    return new Calendar(selected, onChanged, min, max, style, firstDayOfWeek, label, { key: key });
}

