import { BadgeTheme, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, Row, SizeValue, Space, Spacer, StatelessComponent, TypeStyle, VisualNode, VisualNodeExtensions } from "../runtime-exports";

export class EmptyState extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.EmptyState';
    declare icon: VisualNode;
    declare title: VisualNode;
    declare content: any;
    declare action: any;
    declare secondaryAction: any;
    declare style: any;

    constructor(icon?: any, title?: any, content: any = null, style: any = null, action: any = null, secondaryAction: any = null, props?: any) {
        super();
        if (icon !== undefined) this.icon = icon;
        if (title !== undefined) this.title = title;
        if (content !== undefined) this.content = content;
        if (style !== undefined) this.style = style;
        if (action !== undefined) this.action = action;
        if (secondaryAction !== undefined) this.secondaryAction = secondaryAction;
        this.action = action;
        this.secondaryAction = secondaryAction;
        this.icon = icon;
        this.title = title;
        this.content = content;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = BadgeTheme.merge(theme.badge, this.style);
        let wellSize = slot?.wellSize ?? 64;
        let wellContent = VisualNodeExtensions.centered(new Box(new BoxStyle({ foreground: slot?.wellIconColor ?? theme.textMuted, content: new ContentStyle({ iconSize: slot?.wellIconSize ?? 32 }) }), this.icon));
        let well = new Box(new BoxStyle({ width: wellSize, height: wellSize, background: slot?.wellFill ?? theme.surfaceSubtle, cornerRadius: new CornerRadii(theme.shape('full')) }), wellContent);
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'center', padding: EdgeInsets.symmetric(Space.fromFloat(slot?.emptyPaddingX ?? 16), Space.fromFloat(slot?.emptyPaddingY ?? 48)) });
        column.add(well);
        column.add(Spacer.fixed(Space.fromFloat(slot?.wellGap ?? 16)));
        column.add(new Box(new BoxStyle({ foreground: slot?.emptyTitleColor ?? theme.textPrimary, content: new ContentStyle({ role: 'title', type: new TypeStyle(slot?.emptyTitleSize ?? 20, slot?.emptyTitleLineHeight ?? 26, slot?.emptyTitleWeight ?? 'semiBold', 0, Math.fround(1.3)), maxLines: 2 }) }), this.title));
        let content: any; 
        if ((content = this.content) != null) {
            column.add(Spacer.fixed(Space.fromFloat(slot?.bodyGap ?? 6)));
            column.add(new Box(new BoxStyle({ foreground: slot?.emptyBodyColor ?? theme.textSecondary, content: new ContentStyle({ role: 'bodyM', maxLines: 2 }) }), content));
        }
        if (!(this.action == null) || !(this.secondaryAction == null)) {
            column.add(Spacer.fixed(Space.fromFloat(slot?.actionsGap ?? 20)));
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

