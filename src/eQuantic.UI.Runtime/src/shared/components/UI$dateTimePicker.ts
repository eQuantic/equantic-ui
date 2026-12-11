import { CalendarTheme, DateTime, DateTimePicker, InputTheme, VisualNode } from "../runtime-exports";

export function UI$dateTimePicker(selected: DateTime | null = null, onChanged: ((dateTime: DateTime) => void) | null = null, min: DateTime | null = null, max: DateTime | null = null, stepMinutes: number = 30, dateTitle: VisualNode | null = null, timeTitle: VisualNode | null = null, style: InputTheme | null = null, calendarStyle: CalendarTheme | null = null, firstDayOfWeek: string | null = null, dateSemanticLabel: string | null = null, timeSemanticLabel: string | null = null, titleHidden: boolean = false) {
    return new DateTimePicker(selected, onChanged, min, max, stepMinutes, dateTitle, timeTitle, style, calendarStyle, firstDayOfWeek, dateSemanticLabel, timeSemanticLabel, { titleHidden: titleHidden });
}

