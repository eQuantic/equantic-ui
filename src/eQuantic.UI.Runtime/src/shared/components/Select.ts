import { $eq, Anchored, Border, Box, BoxStyle, Brush, BuildContext, Column, EdgeInsets, Flexible, Group, Icon, IconGlyph, InputTheme, KeyChord, PartStyle, Pressable, Row, Shortcut, SizeValue, Spacer, StatefulComponent, StyleDiff, Text, UiComponent, VisualNode } from "../runtime-exports";
import { ControlMetrics$corners } from "./ControlMetrics$corners";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { Field } from "./Field";
import { OptionGroup } from "./OptionGroup";
import { SdkStrings } from "./SdkStrings";
import { TextInput } from "./TextInput";

export class Select extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.Select';
    _open: boolean = false;
    _highlight: number = 0;
    _choices: string[];
    declare options: string[];
    declare groups: OptionGroup[];
    declare selectedIndex: number;
    declare onChanged: ((int: number) => void) | null;
    declare hint: any;
    declare title: any;
    declare semanticLabel: any;
    declare titleHidden: boolean;
    declare style: any;
    declare optionBuilder: ((value: number) => VisualNode) | null;
    declare disabled: boolean;

    constructor(options: any = null, selectedIndex: any = -1, onChanged: any = null, hint: any = null, groups: any = null, style: any = null, optionBuilder: any = null, title: any = null, semanticLabel: any = null, titleHidden: any = false, disabled: any = false, props?: any) {
        super();
        if (this.selectedIndex === undefined) this.selectedIndex = 0;
        if (this.titleHidden === undefined) this.titleHidden = false;
        if (this.disabled === undefined) this.disabled = false;
        this.options = options ?? [];
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.titleHidden = titleHidden;
        this.disabled = disabled;
        this.selectedIndex = selectedIndex;
        this.onChanged = onChanged;
        this.hint = hint;
        this.groups = groups ?? [];
        this.style = style;
        this.optionBuilder = optionBuilder;
        this._choices = Select.flatten(this.options, this.groups);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let named = !(!$eq.text.hasNonWhiteSpace(this.semanticLabel));
        if (this.titleHidden && !named) throw $eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A select whose title is hidden is named by its semanticLabel: give it one, with the words the form ' + 'draws beside it, or show the title (#2061).');
        let title = TextInput.drawn(this.title);
        let theme = context.theme;
        let themed = InputTheme.merge(InputTheme.default, theme.input)!;
        let style = InputTheme.merge(InputTheme.merge(themed.picker, this.style), (this.style?.picker ?? null));
        let slot = InputTheme.merge(themed, style)!;
        let height = ControlMetrics$height(context, 'medium', slot.controls);
        let container = slot.rest?.container ?? new PartStyle();
        let paddingX = container.padding?.start ?? 12;
        let gap = slot.gap ?? 8;
        let corners = ControlMetrics$corners(context, container, 'medium');
        let borderWidth = container.border?.top.width ?? 1;
        let rowHeight = slot.panelRowHeight ?? height;
        let choices = this._choices;
        let hasValue = this.selectedIndex >= 0 && this.selectedIndex < $eq.collections.count(choices);
        let list = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        let index = 0;
        for (const option of $eq.collections.sequenceWalk(this.options)) list.add(this.optionRow(theme, option, (($old) => (index = $old + 1 | 0, $old))(index), gap, paddingX, rowHeight));
        for (const group of $eq.collections.sequenceWalk(this.groups)) {
            let rows = list;
            if ($eq.collections.count(group.options) === 0) continue;
            if (!(!$eq.text.hasNonWhiteSpace(group.label))) {
                rows = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
                rows.add(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(paddingX, 4), width: SizeValue.fill }), new Text(group.label, 'caption', theme.textMuted, 1, null, false, false, null, 0, false, true)));
                list.add(new Group(rows, { label: group.label }));
            }
            for (const option of $eq.collections.sequenceWalk(group.options)) rows.add(this.optionRow(theme, option, (($old) => (index = $old + 1 | 0, $old))(index), gap, paddingX, rowHeight));
        }
        let panel = new Box(new BoxStyle({ background: theme.surface, cornerRadius: corners, border: new Border(borderWidth, slot.panelBorderColor ?? theme.border), elevation: slot.panelElevation ?? 2, padding: EdgeInsets.symmetric(0, 4), clip: true }), list);
        let select: VisualNode = new Field(hasValue ? new Text($eq.collections.item(choices, this.selectedIndex)) : this.hint ?? new Text(SdkStrings.selectHint), title, null, null, null, new Icon(IconGlyph.fromIcons('chevronDown')), null, null, null, null, hasValue, this.disabled, false, this.titleHidden, 'medium', this.style, !named, false, (surface: VisualNode) => {
            let $n4: any; let $n5: any; let $n6: any; let $n7: any; let $n8: any; 
            return new Anchored(new Pressable(($n4 = surface, $n5 = this.disabled ? null : $eq.delegates.bound(this, this.toggle), $n6 = this.disabled, $n7 = this._open && !this.disabled, $n8 = named ? this.semanticLabel : null, $n4), $n5, $n8, null, $n6, $n7), panel, 'bottomStart', null, 4, this._open && !this.disabled, () => this.setState(() => this._open = false), true, false, 'listbox', this._open && $eq.collections.count(this._choices) > 0 ? this._highlight : -1);
        }, { slotKind: (fields: InputTheme) => fields.picker, childIsHint: !hasValue });
        let live = this._open && !this.disabled && $eq.collections.count(choices) > 0;
        select = new Shortcut(select, KeyChord.arrowDown, () => this.setState(() => this._highlight = Math.min($eq.collections.count(choices) - 1 | 0, this._highlight + 1 | 0)), false, live);
        select = new Shortcut(select, KeyChord.arrowUp, () => this.setState(() => this._highlight = Math.max(0, this._highlight - 1 | 0)), false, live);
        select = new Shortcut(select, KeyChord.enter, () => this.choose(this._highlight), false, live);
        return select;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof Select && (fresh = next, true)))) return;
        this.options = fresh.options;
        this.selectedIndex = fresh.selectedIndex;
        this.onChanged = fresh.onChanged;
        this.hint = fresh.hint;
        this.title = fresh.title;
        this.semanticLabel = fresh.semanticLabel;
        this.titleHidden = fresh.titleHidden;
        this.groups = fresh.groups;
        this.style = fresh.style;
        this.optionBuilder = fresh.optionBuilder;
        this._choices = fresh._choices;
        this._highlight = Math.max(0, Math.min(this._highlight, $eq.collections.count(this._choices) - 1 | 0));
        this.disabled = fresh.disabled;
    }

    static flatten(options: string[], groups: OptionGroup[]) {
        return [...options, ...$eq.query.selectMany(groups, (group: OptionGroup) => group.options)];
    }

    optionRow(theme: any, option: string, index: number, gap: number, paddingX: number, rowHeight: number) {
        let selected = index === this.selectedIndex;
        let row = new Row(gap, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: SizeValue.fill });
        let builder: any; 
        if ((builder = this.optionBuilder) != null) row.add(builder(index)); else row.add(new Text(option, 'bodyM', selected ? theme.colors('primary').onSubtle : theme.textPrimary, 1));
        if (selected) {
            row.add(new Flexible(new Spacer()));
            row.add(new Icon(IconGlyph.fromIcons('check'), 16, theme.colors('primary').onSubtle));
        }
        let highlighted = this._open && index === this._highlight;
        let $n9: any; let $n10: any; let $n11: any; 
        return new Pressable(($n9 = new Box(new BoxStyle({ height: rowHeight, padding: EdgeInsets.symmetric(paddingX, 0), width: SizeValue.fill, background: selected ? Brush.fromColorToken(theme.colors('primary').subtle) : highlighted ? Brush.fromColorToken(theme.surfaceSubtle) : null, foreground: selected ? theme.colors('primary').onSubtle : theme.textPrimary, hover: selected ? null : new StyleDiff({ background: theme.surfaceSubtle }) }), row), $n10 = selected, $n11 = this.optionBuilder == null ? null : option, $n9), () => this.choose(index), $n11, $n10, false, null, 'option');
    }

    toggle() {
        return this.setState(() => {
            this._open = !this._open;
            if (this._open) this._highlight = this.selectedIndex >= 0 && this.selectedIndex < $eq.collections.count(this._choices) ? this.selectedIndex : 0;
        });
    }

    choose(index: number) {
        if (index < 0 || index >= $eq.collections.count(this._choices)) return;
        this.onChanged?.(index);
        this.setState(() => this._open = false);
    }
}

