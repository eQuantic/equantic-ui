import { Box, BoxStyle, BuildContext, ContentStyle, CornerRadii, Icon, IconGlyph, LabelPart, Pressable, Row, SelectionControlsTheme, Sizing, StatelessComponent, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$atDensity } from "./ControlMetrics$atDensity";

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
        if (checked !== undefined) this.checked = checked;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (title !== undefined) this.title = title;
        if (style !== undefined) this.style = style;
        if (disabled !== undefined) this.disabled = disabled;
        if (label !== undefined) this.label = label;
        if (error !== undefined) this.error = error;
        if (indeterminate !== undefined) this.indeterminate = indeterminate;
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
        let primary = theme.colors('primary');
        let slot = SelectionControlsTheme.merge(theme.selectionControls, this.style);
        let side = ControlMetrics$atDensity((slot?.box ?? null), context.density) ?? Sizing.selectionBox(context.density);
        let borderColor = this.error ? theme.colors('destructive').base : slot?.borderColor ?? theme.borderStrong;
        let filled = this.checked || this.indeterminate;
        let glyph: VisualNode | null = this.indeterminate ? new Icon(IconGlyph.fromIcons('minus'), 16, primary.onBase) : this.checked ? new Icon(IconGlyph.fromIcons('check'), 16, primary.onBase) : null;
        let boxContent = (glyph == null ? null : VisualNodeExtensions.centered(glyph));
        let box = new Box(new BoxStyle({ width: side, height: side, background: filled ? primary.base : null, cornerRadius: new CornerRadii(slot?.checkboxRadius ?? theme.shape('extraSmall')), borderWidth: filled ? 0 : slot?.borderWidth ?? 2, borderColor: borderColor }), boxContent);
        let row = new Row(slot?.labelGap ?? 12, 'start', 'center', false, null, null, { cross: 'center' });
        row.add(box);
        let content: VisualNode = row;
        let title: any; 
        if ((title = this.title) != null) {
            row.add(new LabelPart(title));
            content = new Box(new BoxStyle({ foreground: this.disabled ? theme.textMuted : theme.textPrimary, content: new ContentStyle({ role: 'bodyM', maxLines: 2 }) }), row);
        }
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; let $n5: any; 
        return new Pressable(($n0 = content, $n1 = this.disabled ? null : this.onChanged, $n2 = this.disabled, $n3 = this.checked, $n4 = this.indeterminate, $n5 = this.label, $n0), $n1, $n5, $n3, $n2, null, 'checkbox', true, false, $n4);
    }
}

