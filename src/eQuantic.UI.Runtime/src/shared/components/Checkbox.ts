import { $eq, Box, BoxStyle, BuildContext, CheckboxParts, CheckboxTheme, ContentStyle, Icon, IconGlyph, LabelPart, PartStyle, Pressable, Row, SelectionControlsTheme, StatelessComponent, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { SelectionParts$around } from "./SelectionParts$around";
import { SelectionParts$lay } from "./SelectionParts$lay";
import { SelectionParts$layers } from "./SelectionParts$layers";
import { SelectionParts$needsABox } from "./SelectionParts$needsABox";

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

    constructor(checked?: any, onChanged: any = null, title: any = null, style: any = null, disabled: any = false, label: any = null, error: any = false, indeterminate: any = false, props?: any) {
        super();
        if (this.checked === undefined) this.checked = false;
        if (this.disabled === undefined) this.disabled = false;
        if (this.error === undefined) this.error = false;
        if (this.indeterminate === undefined) this.indeterminate = false;
        this.checked = checked;
        this.onChanged = onChanged;
        this.title = title;
        this.style = style;
        this.disabled = disabled;
        this.label = label;
        this.error = error;
        this.indeterminate = indeterminate;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let layers = SelectionParts$layers(theme, this.style, (slot: SelectionControlsTheme) => slot.checkbox);
        let mixed = this.indeterminate;
        let selected = this.checked && !mixed;
        let parts = SelectionParts$lay(layers, context.density === 'compact', (set: CheckboxTheme) => set.rest, (set: CheckboxTheme) => set.compact, $eq.delegates.bound(CheckboxParts, CheckboxParts.merge), [selected ? (set: CheckboxTheme) => set.selected : null, mixed ? (set: CheckboxTheme) => set.mixed : null, this.error ? (set: CheckboxTheme) => set.error : null, this.error && (selected || mixed) ? (set: CheckboxTheme) => set.selectedError : null]);
        let gap = this.style?.checkbox?.gap ?? (theme.selectionControls?.checkbox?.gap ?? (SelectionControlsTheme.default.checkbox?.gap ?? 0));
        let look = (parts?.box ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
        let boxContent: VisualNode | null = null;
        if (selected || mixed) {
            let mark = (parts?.mark ?? new PartStyle()).applyTo(new BoxStyle(), theme, 'primary', this.disabled);
            let boxed = SelectionParts$needsABox(mark);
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
        let $n6: any; let $n7: any; let $n8: any; let $n9: any; let $n10: any; let $n11: any; 
        return new Pressable(($n6 = content, $n7 = this.disabled ? null : this.onChanged, $n8 = this.disabled, $n9 = this.checked, $n10 = this.indeterminate, $n11 = this.label, $n6), $n7, $n11, $n9, $n8, null, 'checkbox', true, $n10);
    }
}

