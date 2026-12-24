import { $eq, BuildContext, DateOnly, DateTime, DevelopmentNotices, Flexible, Row, SizeValue, StatefulComponent, TimeOnly, UiComponent } from "../runtime-exports";
import { DatePicker } from "./DatePicker";
import { TimePicker } from "./TimePicker";
import { Focus } from "../focus-nodes";

export class DateTimePicker extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.DateTimePicker';
    _date: any = null;
    _time: any = null;
    _focusNode: any = null;
    _autofocus: boolean = false;
    _reported: any = null;
    declare selected: any;
    declare onChanged: ((dateTime: DateTime) => void) | null;
    declare min: any;
    declare max: any;
    declare stepMinutes: number;
    declare dateTitle: any;
    declare timeTitle: any;
    declare dateSemanticLabel: any;
    declare timeSemanticLabel: any;
    declare style: any;
    declare calendarStyle: any;
    declare firstDayOfWeek: any;
    declare disabled: boolean;
    declare titleHidden: boolean;

    constructor(selected: any = null, onChanged: any = null, min: any = null, max: any = null, stepMinutes: any = 30, dateTitle: any = null, timeTitle: any = null, style: any = null, calendarStyle: any = null, firstDayOfWeek: any = null, dateSemanticLabel: any = null, timeSemanticLabel: any = null, titleHidden: any = false, disabled: any = false, focusNode: any = null, autofocus: any = false, props?: any) {
        super();
        if (selected !== undefined) this.selected = selected;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (min !== undefined) this.min = min;
        if (max !== undefined) this.max = max;
        if (stepMinutes !== undefined) this.stepMinutes = stepMinutes;
        if (dateTitle !== undefined) this.dateTitle = dateTitle;
        if (timeTitle !== undefined) this.timeTitle = timeTitle;
        if (style !== undefined) this.style = style;
        if (calendarStyle !== undefined) this.calendarStyle = calendarStyle;
        if (firstDayOfWeek !== undefined) this.firstDayOfWeek = firstDayOfWeek;
        if (dateSemanticLabel !== undefined) this.dateSemanticLabel = dateSemanticLabel;
        if (timeSemanticLabel !== undefined) this.timeSemanticLabel = timeSemanticLabel;
        if (titleHidden !== undefined) this.titleHidden = titleHidden;
        if (disabled !== undefined) this.disabled = disabled;
        if (this.stepMinutes === undefined) this.stepMinutes = 0;
        if (this.disabled === undefined) this.disabled = false;
        if (this.titleHidden === undefined) this.titleHidden = false;
        this.selected = selected;
        this.onChanged = onChanged;
        this.min = min;
        this.max = max;
        this.stepMinutes = stepMinutes;
        this.dateTitle = dateTitle;
        this.timeTitle = timeTitle;
        this.dateSemanticLabel = dateSemanticLabel;
        this.timeSemanticLabel = timeSemanticLabel;
        this.style = style;
        this.calendarStyle = calendarStyle;
        this.firstDayOfWeek = firstDayOfWeek;
        this.titleHidden = titleHidden;
        this.disabled = disabled;
        this._focusNode = focusNode;
        this._autofocus = autofocus;
        let value: any; 
        this._date = (value = selected) != null ? $eq.time.dateOnly.fromDateTime(value) : null;
        let moment: any; 
        this._time = (moment = selected) != null ? $eq.time.timeOnly.fromDateTime(moment) : null;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let row = new Row(12, 'start', 'center', false, null, null, { cross: 'start', width: SizeValue.fill });
        let lower: any; let upper: any; 
        row.add(new Flexible(new DatePicker(this._date, $eq.delegates.bound(this, this.pickDate), (lower = this.min) != null ? $eq.time.dateOnly.fromDateTime(lower) : null, (upper = this.max) != null ? $eq.time.dateOnly.fromDateTime(upper) : null, this.dateTitle, this.style, this.calendarStyle, this.firstDayOfWeek, this.dateSemanticLabel, this.titleHidden, this.disabled, null, false, { composed: true })));
        row.add(new Flexible(new TimePicker(this._time, $eq.delegates.bound(this, this.pickTime), this.stepMinutes, null, null, this.titleHidden ? null : this.timeTitle, this.style, this.timeSemanticLabel, this.disabled, { composed: true })));
        return new Focus(row, this._focusNode, this._autofocus);
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof DateTimePicker && (fresh = next, true)))) return;
        let said: any; 
        if ((said = this._reported) != null && fresh.selected == null) DevelopmentNotices.say(`A DateTimePicker reported ${$eq.text.format(said, 'g')} through onChanged and was drawn again with no moment, ` + 'so its fields emptied: a picker shows the moment it is handed. Hand it back the moment onChanged reports.');
        this._reported = null;
        let moved = !$eq.equals(fresh.selected, this.selected);
        this.selected = fresh.selected;
        this.onChanged = fresh.onChanged;
        this.min = fresh.min;
        this.max = fresh.max;
        this.stepMinutes = fresh.stepMinutes;
        this.dateTitle = fresh.dateTitle;
        this.timeTitle = fresh.timeTitle;
        this.dateSemanticLabel = fresh.dateSemanticLabel;
        this.timeSemanticLabel = fresh.timeSemanticLabel;
        this.style = fresh.style;
        this.calendarStyle = fresh.calendarStyle;
        this.firstDayOfWeek = fresh.firstDayOfWeek;
        this.disabled = fresh.disabled;
        this.titleHidden = fresh.titleHidden;
        this._focusNode = fresh._focusNode;
        this._autofocus = fresh._autofocus;
        if (moved) {
            let value: any; 
            this._date = (value = this.selected) != null ? $eq.time.dateOnly.fromDateTime(value) : null;
            let moment: any; 
            this._time = (moment = this.selected) != null ? $eq.time.timeOnly.fromDateTime(moment) : null;
        }
    }

    pickDate(day: DateOnly) {
        this.setState(() => this._date = day);
        this.report();
    }

    pickTime(time: TimeOnly) {
        this.setState(() => this._time = time);
        this.report();
    }

    report() {
        let day: any; let time: any; 
        if (!((day = this._date) != null) || !((time = this._time) != null)) return;
        let moment = day.toDateTime(time);
        let min: any; 
        if ((min = this.min) != null && (moment.compareTo(min) < 0)) return;
        let max: any; 
        if ((max = this.max) != null && (moment.compareTo(max) > 0)) return;
        this.selected = moment;
        if (!(this.onChanged == null)) this._reported = moment;
        this.onChanged?.(moment);
    }
}

