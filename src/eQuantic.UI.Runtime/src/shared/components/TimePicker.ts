import { Anchored, Border, Box, BoxStyle, Brush, BuildContext, Column, ContentStyle, CornerRadii, DevelopmentNotices, EdgeInsets, Flexible, Icon, IconGlyph, InputTheme, KeyChord, LabelPart, Pressable, Row, ScrollView, Shortcut, SizeValue, Space, Spacer, StatefulComponent, StyleDiff, Text, UiComponent, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { SdkStrings } from "./SdkStrings";
import { TextInput } from "./TextInput";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";
import { timeOnly as $eq$time$timeOnly, TimeOnly } from "../../utils/datetime";
import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { equals as $eq$equals } from "../../utils/equals";
import { format as $eq$text$format } from "../../utils/format";
import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { hasNonWhiteSpace as $eq$text$hasNonWhiteSpace } from "../../utils/white-space";

export class TimePicker extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.TimePicker';
    _open: boolean = false;
    _highlight: number = 0;
    _reported: any = null;
    _composed: boolean = false;
    static panelHeight: number = 260;
    declare selected: any;
    declare onChanged: ((timeOnly: TimeOnly) => void) | null;
    declare stepMinutes: number;
    declare min: any;
    declare max: any;
    declare title: any;
    declare semanticLabel: any;
    declare style: any;
    declare disabled: boolean;

    get composed() {
        return this._composed;
    }

    set composed(value) {
        this._composed = value;
    }

    constructor(selected: any = null, onChanged: any = null, stepMinutes: any = 30, min: any = null, max: any = null, title: any = null, style: any = null, semanticLabel: any = null, disabled: any = false, props?: any) {
        super();
        if (this.stepMinutes === undefined) this.stepMinutes = 0;
        if (this.disabled === undefined) this.disabled = false;
        this.selected = selected;
        this.onChanged = onChanged;
        this.stepMinutes = TimePicker.step(stepMinutes);
        this.min = min;
        this.max = max;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.style = style;
        this.disabled = disabled;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let named = !(!$eq$text$hasNonWhiteSpace(this.semanticLabel));
        let title = TextInput.drawn(this.title);
        let theme = context.theme;
        let input = InputTheme.merge(theme.input, this.style);
        let height = ControlMetrics$height(context, 'medium', (input?.controls ?? null));
        let paddingX = input?.pickerPaddingX ?? 12;
        let gap = input?.pickerGap ?? 8;
        let radius = input?.radius ?? theme.shape('medium');
        let borderWidth = input?.borderWidth ?? 1;
        let rowHeight = input?.panelRowHeight ?? height;
        let open = this._open && !this.disabled;
        let times = open ? this.slots() : [];
        let highlight = $eq$collections$count(times) > 0 ? Math.min(this._highlight, $eq$collections$count(times) - 1 | 0) : -1;
        let field = new Row(gap, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: SizeValue.fill });
        field.add(new Icon(IconGlyph.fromIcons('clock'), input?.iconSize ?? 20, theme.textMuted));
        let value: any; 
        field.add(new Text((value = this.selected) != null ? TimePicker.format(value) : SdkStrings.chooseTime, 'bodyM', this.selected == null ? theme.textMuted : theme.textPrimary, 1));
        field.add(new Flexible(new Spacer()));
        field.add(new Icon(IconGlyph.fromIcons('chevronDown'), 16, theme.textSecondary));
        let box = new Box(new BoxStyle({ height: height, width: SizeValue.fill, padding: EdgeInsets.symmetric(Space.fromFloat(paddingX), Space.fromFloat(0)), background: input?.fill ?? theme.surface, cornerRadius: new CornerRadii(radius), border: new Border(borderWidth, input?.borderColor ?? theme.borderStrong), opacity: this.disabled ? theme.disabledOpacity : null, hover: this.disabled ? null : new StyleDiff({ border: new Border(borderWidth, theme.colors('primary').base) }) }), field);
        let list = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (let i = 0; i < $eq$collections$count(times); i = i + 1 | 0) {
            let slot = $eq$collections$item(times, i);
            let picked = $eq$equals(this.selected, slot);
            let highlighted = i === highlight;
            let row = new Row(gap, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: SizeValue.fill });
            row.add(new Text(TimePicker.format(slot), 'bodyM', picked ? theme.colors('primary').onSubtle : theme.textPrimary, 1));
            list.add(new Pressable(new Box(new BoxStyle({ height: rowHeight, padding: EdgeInsets.symmetric(Space.fromFloat(paddingX), Space.fromFloat(0)), width: SizeValue.fill, background: picked ? Brush.fromColorToken(theme.colors('primary').subtle) : highlighted ? Brush.fromColorToken(theme.surfaceSubtle) : null, hover: picked ? null : new StyleDiff({ background: theme.surfaceSubtle }) }), row), () => this.pick(slot), null, picked, false, null, 'option'));
        }
        let panel = new Box(new BoxStyle({ background: theme.surface, cornerRadius: new CornerRadii(radius), border: new Border(borderWidth, input?.panelBorderColor ?? theme.border), elevation: input?.panelElevation ?? 2, padding: EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(4)), height: SizeValue.fixed(TimePicker.panelHeight), clip: true }), new ScrollView(list));
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
        let picker: VisualNode = new Anchored(new Pressable(($n0 = box, $n1 = this.disabled ? null : $eq$delegates$bound(this, this.toggle), $n2 = this.disabled, $n3 = named ? this.semanticLabel : title == null ? SdkStrings.chooseTime : null, $n4 = this._open && !this.disabled, $n0), $n1, $n3, null, $n2, $n4), panel, 'bottomStart', null, null, open, $eq$delegates$bound(this, this.close), true, false, 'listbox', open ? highlight : -1);
        let moving = open && highlight >= 0;
        picker = new Shortcut(picker, KeyChord.escape, $eq$delegates$bound(this, this.close), false, open);
        picker = new Shortcut(picker, KeyChord.arrowDown, () => this.setState(() => this._highlight = Math.min($eq$collections$count(times) - 1 | 0, highlight + 1 | 0)), false, moving);
        picker = new Shortcut(picker, KeyChord.arrowUp, () => this.setState(() => this._highlight = Math.max(0, highlight - 1 | 0)), false, moving);
        picker = new Shortcut(picker, KeyChord.enter, () => this.pick($eq$collections$item(times, highlight)), false, moving);
        if (title == null) return picker;
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        let drawn = new Box(new BoxStyle({ foreground: theme.textSecondary, content: new ContentStyle({ role: input?.labelRole ?? 'label' }), padding: new EdgeInsets(0, 0, 0, input?.labelGap ?? 6) }), title);
        column.add(named ? drawn : new LabelPart(drawn));
        column.add(picker);
        return column;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof TimePicker && (fresh = next, true)))) return;
        let said: any; 
        if ((said = this._reported) != null && fresh.selected == null && !this.composed) DevelopmentNotices.say(`A TimePicker reported ${$eq$text$format(said, 't')} through onChanged and was drawn again with no time, ` + 'so its field emptied: a picker shows the time it is handed. Hand it back the time onChanged reports.');
        this._reported = null;
        this.selected = fresh.selected;
        this.onChanged = fresh.onChanged;
        this.stepMinutes = TimePicker.step(fresh.stepMinutes);
        this.min = fresh.min;
        this.max = fresh.max;
        this.title = fresh.title;
        this.semanticLabel = fresh.semanticLabel;
        this.style = fresh.style;
        this.disabled = fresh.disabled;
        this._composed = fresh.composed;
    }

    static step(minutes: number) {
        return minutes < 1 ? 1 : minutes;
    }

    slots() {
        let slots: TimeOnly[] = [];
        let first = this.min ?? $eq$time$timeOnly(0, 0);
        let last = this.max ?? $eq$time$timeOnly(23, 59);
        for (let at = first; (at.compareTo(last) <= 0); at = at.addMinutes(this.stepMinutes)) {
            $eq$collections$listAdd(slots, at);
            if ((at.addMinutes(this.stepMinutes).compareTo(at) <= 0)) break;
        }
        return slots;
    }

    pick(time: TimeOnly) {
        if (!(this.onChanged == null)) this._reported = time;
        this.onChanged?.(time);
        this.setState(() => this._open = false);
    }

    toggle() {
        return this.setState(() => {
            this._open = !this._open;
            if (this._open) {
                let value: any; 
                this._highlight = (value = this.selected) != null ? this.slotOf(value) : 0;
            }
        });
    }

    slotOf(value: TimeOnly) {
        let times = this.slots();
        for (let i = 0; i < $eq$collections$count(times); i = i + 1 | 0) {
            if ($eq$collections$item(times, i).equals(value)) return i;
        }
        return 0;
    }

    close() {
        return this.setState(() => this._open = false);
    }

    static format(time: TimeOnly) {
        return `${$eq$text$format(time, 't')}`;
    }
}

