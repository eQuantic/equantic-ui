import { $eq, AppThemeExtensions, BuildContext, Column, ListTheme, SizeValue, Space, StatelessComponent, Theme } from "../runtime-exports";
import { Divider } from "./Divider";
import { ListItem } from "./ListItem";

export class List extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.List';
    declare items: ListItem[];
    declare dividers: boolean;
    declare style: any;

    constructor(items?: any, dividers: any = true, style: any = null, props?: any) {
        super();
        if (items !== undefined) this.items = items;
        if (dividers !== undefined) this.dividers = dividers;
        if (style !== undefined) this.style = style;
        if (this.dividers === undefined) this.dividers = false;
        this.items = items;
        this.dividers = dividers;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = this.style == null ? context.theme : AppThemeExtensions.with(context.theme, null, null, null, null, null, null, null, null, null, null, null, null, null, ListTheme.merge(context.theme.list, this.style));
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        for (let i = 0; i < $eq.collections.count(this.items); i = i + 1 | 0) {
            column.add($eq.collections.item(this.items, i));
            if (this.dividers && i < ($eq.collections.count(this.items) - 1 | 0)) column.add(new Divider('leading', 'horizontal', null, { leadingInset: Space.fromFloat($eq.collections.item(this.items, i).contentInset(theme)) }));
        }
        return this.style == null ? column : new Theme(theme, column);
    }
}

