import { $eq, Adjustable, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, LabelPart, Pressable, Row, SelectionControlsTheme, SizeValue, Sizing, StatelessComponent, Text, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { ControlMetrics$atDensity } from "./ControlMetrics$atDensity";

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
        let primary = theme.colors('primary');
        let slot = SelectionControlsTheme.merge(theme.selectionControls, this.style);
        let side = ControlMetrics$atDensity((slot?.radioSize ?? null), context.density) ?? (ControlMetrics$atDensity((slot?.box ?? null), context.density) ?? Sizing.selectionBox(context.density));
        let dot = ControlMetrics$atDensity((slot?.radioDot ?? null), context.density) ?? Sizing.radioDot(context.density);
        let options = new Column(4, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (let i = 0; i < $eq.collections.count(this.options); i = i + 1 | 0) {
            let isSelected = i === this.selected;
            let index = i;
            let circleContent = isSelected ? VisualNodeExtensions.centered(new Box(new BoxStyle({ width: dot, height: dot, background: primary.base, cornerRadius: new CornerRadii(theme.shape('full')) }))) : null;
            let circle = new Box(new BoxStyle({ width: side, height: side, cornerRadius: new CornerRadii(theme.shape('full')), borderWidth: slot?.borderWidth ?? 2, borderColor: isSelected ? primary.base : slot?.borderColor ?? theme.borderStrong }), circleContent);
            let row = new Row(slot?.labelGap ?? 12, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: slot?.radioRowHeight ?? 44 });
            row.add(circle);
            let textColor = this.disabled ? theme.textMuted : theme.textPrimary;
            let build: any; 
            row.add((build = this.optionBuilder) != null ? new Box(new BoxStyle({ foreground: textColor }), build(index)) : new Text($eq.collections.item(this.options, i), 'bodyM', textColor, 1));
            let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
            options.add(new Pressable(($n0 = row, $n1 = this.disabled || this.onChanged == null || isSelected ? null : () => this.onChanged!(index), $n2 = this.disabled, $n3 = $eq.collections.item(this.options, i), $n0), $n1, $n3, isSelected, $n2, null, 'radio'));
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
            let look = new BoxStyle({ foreground: theme.textMuted, content: new ContentStyle({ role: 'caption', maxLines: 1 }) });
            let heading = new Box(look, title);
            column.add(isGroup ? new LabelPart(heading) : heading);
        }
        column.add(group);
        return column;
    }
}

