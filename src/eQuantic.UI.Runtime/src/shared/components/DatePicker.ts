import { $eq, AdaptiveNode, Anchored, Box, BoxStyle, BuildContext, CalendarTheme, CornerRadii, DateOnly, DevelopmentNotices, EdgeInsets, Icon, IconGlyph, KeyChord, Pressable, Row, Shortcut, SizeValue, StatefulComponent, UiComponent, VisualNode } from "../runtime-exports";
import { BottomSheet } from "./BottomSheet";
import { Calendar } from "./Calendar";
import { SdkStrings } from "./SdkStrings";
import { TextInput } from "./TextInput";

export class DatePicker extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.DatePicker';
    _open: boolean = false;
    _typing: any = null;
    _reported: any = null;
    _composed: boolean = false;
    declare selected: any;
    declare onChanged: ((dateOnly: DateOnly) => void) | null;
    declare min: any;
    declare max: any;
    declare title: any;
    declare semanticLabel: any;
    declare style: any;
    declare calendarStyle: any;
    declare firstDayOfWeek: any;
    declare disabled: boolean;
    declare focusNode: any;
    declare autofocus: boolean;
    declare titleHidden: boolean;

    get composed() {
        return this._composed;
    }

    set composed(value) {
        this._composed = value;
    }

    constructor(selected: any = null, onChanged: any = null, min: any = null, max: any = null, title: any = null, style: any = null, calendarStyle: any = null, firstDayOfWeek: any = null, semanticLabel: any = null, titleHidden: any = false, disabled: any = false, focusNode: any = null, autofocus: any = false, props?: any) {
        super();
        if (selected !== undefined) this.selected = selected;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (min !== undefined) this.min = min;
        if (max !== undefined) this.max = max;
        if (title !== undefined) this.title = title;
        if (style !== undefined) this.style = style;
        if (calendarStyle !== undefined) this.calendarStyle = calendarStyle;
        if (firstDayOfWeek !== undefined) this.firstDayOfWeek = firstDayOfWeek;
        if (semanticLabel !== undefined) this.semanticLabel = semanticLabel;
        if (titleHidden !== undefined) this.titleHidden = titleHidden;
        if (disabled !== undefined) this.disabled = disabled;
        if (focusNode !== undefined) this.focusNode = focusNode;
        if (autofocus !== undefined) this.autofocus = autofocus;
        if (this.disabled === undefined) this.disabled = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.titleHidden === undefined) this.titleHidden = false;
        this.selected = selected;
        this.onChanged = onChanged;
        this.min = min;
        this.max = max;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.style = style;
        this.calendarStyle = calendarStyle;
        this.firstDayOfWeek = firstDayOfWeek;
        this.titleHidden = titleHidden;
        this.disabled = disabled;
        this.focusNode = focusNode;
        this.autofocus = autofocus;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let value: any; 
        let shown = this._typing ?? ((value = this.selected) != null ? DatePicker.format(value) : '');
        let typed: any; 
        let invalid = (($0) => (($0 != null && $0.length > 0) && (typed = $0, true)))(this._typing) && DatePicker.parse(typed) == null;
        let slot = CalendarTheme.merge(theme.calendar, this.calendarStyle);
        let panel = new Box(new BoxStyle({ background: slot?.panelFill ?? theme.surface, cornerRadius: new CornerRadii(slot?.panelRadius ?? theme.shape('medium')), borderWidth: slot?.panelBorderWidth ?? 1, borderColor: slot?.panelBorderColor ?? theme.border, elevation: slot?.panelElevation ?? 2, padding: EdgeInsets.all(slot?.panelPadding ?? 12) }), new Calendar(this.selected, $eq.delegates.bound(this, this.pick), this.min, this.max, this.calendarStyle, this.firstDayOfWeek));
        let opener = new AdaptiveNode(this.sheetOpener(theme, slot), this.dockedOpener(theme, slot, panel));
        return new TextInput(shown, $eq.delegates.bound(this, this.type), this.title, SdkStrings.dateFormatHint, null, VisualNode.fromString(invalid ? SdkStrings.dateFormatHint : null), null, 'large', this.disabled ? null : opener, 'text', null, null, this.style, this.semanticLabel, this.disabled, this.autofocus, false, this.focusNode, null, 1, { titleHidden: this.titleHidden });
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof DatePicker && (fresh = next, true)))) return;
        let said: any; 
        if ((said = this._reported) != null && fresh.selected == null && !this.composed) DevelopmentNotices.say(`A DatePicker reported ${$eq.text.format(said, 'd')} through onChanged and was drawn again with no date, ` + 'so its field emptied: a picker shows the date it is handed. Hand it back the day onChanged reports.');
        this._reported = null;
        let buffer: any; 
        if ((buffer = this._typing) != null && !$eq.equals(DatePicker.parse(buffer), fresh.selected)) this._typing = null;
        this.selected = fresh.selected;
        this.onChanged = fresh.onChanged;
        this.min = fresh.min;
        this.max = fresh.max;
        this.title = fresh.title;
        this.semanticLabel = fresh.semanticLabel;
        this.style = fresh.style;
        this.calendarStyle = fresh.calendarStyle;
        this.firstDayOfWeek = fresh.firstDayOfWeek;
        this.disabled = fresh.disabled;
        this.focusNode = fresh.focusNode;
        this.autofocus = fresh.autofocus;
        this.titleHidden = fresh.titleHidden;
        this._composed = fresh.composed;
    }

    openerGlyph(theme: any, slot: any) {
        return new Pressable(new Icon(IconGlyph.fromIcons('calendar'), slot?.openerIconSize ?? 20, slot?.openerColor ?? theme.textSecondary), $eq.delegates.bound(this, this.toggle), { label: SdkStrings.chooseDate, expanded: this._open });
    }

    dockedOpener(theme: any, slot: any, panel: VisualNode) {
        let opener: VisualNode = new Anchored(this.openerGlyph(theme, slot), panel, 'bottomEnd', null, 4, this._open && !this.disabled, $eq.delegates.bound(this, this.close), false, false, 'dialog');
        return new Shortcut(opener, KeyChord.escape, $eq.delegates.bound(this, this.close), false, this._open && !this.disabled);
    }

    sheetOpener(theme: any, slot: any) {
        let opener = new Row(0);
        opener.add(this.openerGlyph(theme, slot));
        if (!this._open || this.disabled) return opener;
        let centred = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, main: 'center' });
        centred.add(new Calendar(this.selected, $eq.delegates.bound(this, this.pick), this.min, this.max, this.calendarStyle, this.firstDayOfWeek));
        opener.add(new BottomSheet(centred, $eq.delegates.bound(this, this.close), true, SdkStrings.chooseDate, null, { fill: (slot?.panelFill ?? null) }));
        return opener;
    }

    pick(day: DateOnly) {
        if (!(this.onChanged == null)) this._reported = day;
        this.onChanged?.(day);
        this.setState(() => {
            this._open = false;
            this._typing = null;
        });
    }

    type(text: string) {
        let parsed = DatePicker.parse(text);
        let day: any; 
        if ((day = parsed) != null && this.inRange(day)) {
            if (!(this.onChanged == null)) this._reported = day;
            this.onChanged?.(day);
        }
        this.setState(() => this._typing = text);
    }

    toggle() {
        return this.setState(() => this._open = !this._open);
    }

    close() {
        return this.setState(() => this._open = false);
    }

    inRange(day: DateOnly) {
        let min: any; let max: any; 
        return (!((min = this.min) != null) || (day.compareTo(min) >= 0)) && (!((max = this.max) != null) || (day.compareTo(max) <= 0));
    }

    static format(day: DateOnly) {
        return `${$eq.text.format(day, 'd')}`;
    }

    static parse(text: string) {
        let day!: DateOnly; 
        return ((day = ($eq.time.dateOnly.tryParse(text))!) !== undefined || ((day = $eq.time.dateOnly.minValue()), false)) ? day : null;
    }
}

