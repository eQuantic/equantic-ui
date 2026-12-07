import { BadgeTheme, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, Icon, Row, SizeValue, Spacer, StatelessComponent, Text, TypeStyle, VisualNodeExtensions } from "../runtime-exports";

export class EmptyState extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.EmptyState';
    declare icon: Icon;
    declare title: string;
    declare body: any;
    declare action: any;
    declare secondaryAction: any;
    declare style: any;

    constructor(icon?: any, title?: any, body: any = null, style: any = null, props?: any) {
        super();
        if (icon !== undefined) this.icon = icon;
        if (title !== undefined) this.title = title;
        if (body !== undefined) this.body = body;
        if (style !== undefined) this.style = style;
        this.icon = icon;
        this.title = title;
        this.body = body;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = BadgeTheme.merge(theme.badge, this.style);
        let wellSize = slot?.wellSize ?? 64;
        let wellContent = VisualNodeExtensions.centered(new Icon(this.icon.glyph, slot?.wellIconSize ?? 32, slot?.wellIconColor ?? theme.textMuted));
        let well = new Box(new BoxStyle({ width: wellSize, height: wellSize, background: slot?.wellFill ?? theme.surfaceSubtle, cornerRadius: new CornerRadii(theme.shape('full')) }), wellContent);
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'center', padding: EdgeInsets.symmetric(slot?.emptyPaddingX ?? 16, slot?.emptyPaddingY ?? 48) });
        column.add(well);
        column.add(Spacer.fixed(slot?.wellGap ?? 16));
        column.add(new Text(this.title, 'title', slot?.emptyTitleColor ?? theme.textPrimary, 2, null, false, false, null, 0, { styleOverride: new TypeStyle(slot?.emptyTitleSize ?? 20, slot?.emptyTitleLineHeight ?? 26, slot?.emptyTitleWeight ?? 'semiBold', 0, Math.fround(1.3)) }));
        let body: any; 
        if ((body = this.body) != null) {
            column.add(Spacer.fixed(slot?.bodyGap ?? 6));
            column.add(new Text(body, 'bodyM', slot?.emptyBodyColor ?? theme.textSecondary, 2));
        }
        if (!(this.action == null) || !(this.secondaryAction == null)) {
            column.add(Spacer.fixed(slot?.actionsGap ?? 20));
            let actions = new Row(slot?.actionSpacing ?? 8, 'start', 'center', false, null, null, { main: 'center' });
            let action: any; 
            if ((action = this.action) != null) actions.add(action);
            let secondary: any; 
            if ((secondary = this.secondaryAction) != null) actions.add(secondary);
            column.add(actions);
        }
        return column;
    }
}

