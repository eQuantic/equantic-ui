import { $eq, Adjustable, Box, BoxStyle, BuildContext, Column, ContentStyle, LabelPart, PartStyle, Pressable, RadioParts, RadioTheme, Row, SelectionControlsTheme, SizeValue, StatelessComponent, Text, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { SelectionParts$around } from "./SelectionParts$around";
import { SelectionParts$lay } from "./SelectionParts$lay";
import { SelectionParts$layers } from "./SelectionParts$layers";

export class RadioGroup extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.RadioGroup';
    declare options: string[];
    declare selected: number;
    declare onChanged: ((int: number) => void) | null;
    declare title: any;
    declare disabled: boolean;
    declare optionBuilder: ((value: number) => VisualNode) | null;
    declare style: any;

    constructor(options?: any, selected?: any, onChanged: any = null, title: any = null, optionBuilder: any = null, style: any = null, props?: any) {
        super();
        if (options !== undefined) this.options = options;
        if (selected !== undefined) this.selected = selected;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (title !== undefined) this.title = title;
        if (optionBuilder !== undefined) this.optionBuilder = optionBuilder;
        if (style !== undefined) this.style = style;
        if (this.selected === undefined) this.selected = 0;
        if (this.disabled === undefined) this.disabled = false;
        this.options = options;
        this.selected = selected;
        this.onChanged = onChanged;
        this.title = title;
        this.optionBuilder = optionBuilder;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let layers = SelectionParts$layers(theme, this.style, (slot) => slot.radio);
        let compact = context.density === 'compact';
        let rest = SelectionParts$lay(layers, compact, (set) => set.rest, (set) => set.compact, $eq.delegates.bound(RadioParts, RadioParts.merge));
        let chosen = SelectionParts$lay(layers, compact, (set) => set.rest, (set) => set.compact, $eq.delegates.bound(RadioParts, RadioParts.merge), (set) => set.selected);
        let numbers = RadioTheme.merge(RadioTheme.merge(SelectionControlsTheme.default.radio, (theme.selectionControls?.radio ?? null)), (this.style?.radio ?? null));
        let options = new Column(numbers?.optionGap ?? 0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (let i = 0; i < $eq.collections.count(this.options); i = i + 1 | 0) {
            let isSelected = i === this.selected;
            let index = i;
            let parts = isSelected ? chosen : rest;
            let ring = (parts?.ring ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
            let dot = isSelected ? VisualNodeExtensions.centered(new Box((parts?.dot ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled))) : null;
            let circle = SelectionParts$around(new Box(ring, dot), ring.width.value, ring.height.value, (parts?.stateLayer ?? null), theme, this.disabled);
            let row = new Row(numbers?.gap ?? 0, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: numbers?.rowHeight ?? 0 });
            row.add(circle);
            let stated = parts?.label ?? new PartStyle();
            let label = stated.applyTo(new BoxStyle(), theme, 'primary', this.disabled);
            let boxed = !(new PartStyle({ ...stated, role: null, type: null, foreground: null, disabled: null })).statesNothing();
            let build: any; 
            if ((build = this.optionBuilder) != null) row.add(new Box(boxed ? label : new BoxStyle({ foreground: label.foreground }), build(index))); else {
                let text = new Text($eq.collections.item(this.options, i), label.content?.role ?? 'bodyM', label.foreground, 1, null, false, false, (label.content?.type ?? null));
                row.add(boxed ? new Box(label, text) : text);
            }
            options.add(new Pressable(row, this.disabled || this.onChanged == null || isSelected ? null : () => this.onChanged!(index), { disabled: this.disabled, label: $eq.collections.item(this.options, i), role: 'radio', selected: isSelected }));
        }
        let group: VisualNode = options;
        let isGroup = false;
        let changed: any; 
        if (!this.disabled && (changed = this.onChanged) != null && $eq.collections.count(this.options) > 0) {
            isGroup = true;
            let count = $eq.collections.count(this.options);
            group = new Adjustable(options, (direction: number) => changed($eq.num.intRem((this.selected + direction | 0) + count | 0, count)), null, 'radiogroup');
        }
        let column = new Column(4, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        let title: any; 
        if ((title = this.title) != null) {
            let look = (rest?.title ?? new PartStyle()).applyTo(new BoxStyle({ content: new ContentStyle({ maxLines: 1 }) }), theme, 'primary');
            let heading = new Box(look, title);
            column.add(isGroup ? new LabelPart(heading) : heading);
        }
        column.add(group);
        return column;
    }
}

