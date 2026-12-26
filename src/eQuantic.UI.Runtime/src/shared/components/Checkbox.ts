import { $eq, Box, BoxStyle, BuildContext, CheckboxParts, ContentStyle, Icon, IconGlyph, LabelPart, PartStyle, Pressable, Row, SelectionControlsTheme, StatelessComponent, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { SelectionParts$around } from "./SelectionParts$around";
import { SelectionParts$lay } from "./SelectionParts$lay";
import { SelectionParts$layers } from "./SelectionParts$layers";

export class Checkbox extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Checkbox';
    declare checked: boolean;
    declare onChanged: (() => void) | null;
    declare title: any;
    declare label: any;
    declare disabled: boolean;
    declare error: boolean;
    declare indeterminate: boolean;
    declare style: any;

    constructor(checked?: any, onChanged: any = null, title: any = null, style: any = null, props?: any) {
        super();
        if (checked !== undefined) this.checked = checked;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (title !== undefined) this.title = title;
        if (style !== undefined) this.style = style;
        if (this.checked === undefined) this.checked = false;
        if (this.disabled === undefined) this.disabled = false;
        if (this.error === undefined) this.error = false;
        if (this.indeterminate === undefined) this.indeterminate = false;
        this.checked = checked;
        this.onChanged = onChanged;
        this.title = title;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let layers = SelectionParts$layers(theme, this.style, (slot) => slot.checkbox);
        let mixed = this.indeterminate;
        let selected = this.checked && !mixed;
        let parts = SelectionParts$lay(layers, context.density === 'compact', (set) => set.rest, (set) => set.compact, $eq.delegates.bound(CheckboxParts, CheckboxParts.merge), selected ? (set) => set.selected : null, mixed ? (set) => set.mixed : null, this.error ? (set) => set.error : null, this.error && (selected || mixed) ? (set) => set.selectedError : null);
        let gap = this.style?.checkbox?.gap ?? (theme.selectionControls?.checkbox?.gap ?? (SelectionControlsTheme.default.checkbox?.gap ?? 0));
        let look = (parts?.box ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
        let boxContent: VisualNode | null = null;
        if (selected || mixed) {
            let stated = parts?.mark ?? new PartStyle();
            let mark = stated.applyTo(new BoxStyle(), theme, 'primary', this.disabled);
            let boxed = !(new PartStyle({ ...stated, iconSize: null, foreground: null, disabled: null })).statesNothing();
            let glyph = new Icon(IconGlyph.fromIcons(mixed ? 'minus' : 'check'), mark.content?.iconSize ?? 16, boxed ? null : mark.foreground);
            boxContent = VisualNodeExtensions.centered((boxed ? new Box(mark, glyph) : glyph));
        }
        let box = SelectionParts$around(new Box(look, boxContent), look.width.value, look.height.value, (parts?.stateLayer ?? null), theme, this.disabled);
        let row = new Row(gap, 'start', 'center', false, null, null, { cross: 'center' });
        row.add(box);
        let content: VisualNode = row;
        let title: any; 
        if ((title = this.title) != null) {
            row.add(new LabelPart(title));
            content = new Box((parts?.label ?? new PartStyle()).applyTo(new BoxStyle({ content: new ContentStyle({ maxLines: 2 }) }), theme, 'primary', this.disabled), row);
        }
        return new Pressable(content, this.disabled ? null : this.onChanged, { disabled: this.disabled, role: 'checkbox', selected: this.checked, mixed: this.indeterminate, label: this.label });
    }
}

