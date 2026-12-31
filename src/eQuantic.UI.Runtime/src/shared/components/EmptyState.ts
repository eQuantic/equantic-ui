import { BadgeTheme, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, Row, SizeValue, Space, Spacer, StatelessComponent, TypeScaling, TypeStyle, VisualNode, VisualNodeExtensions } from "../runtime-exports";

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
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'center', padding: EdgeInsets.symmetric(slot?.emptyPaddingX ?? Space.fromFloat(16), slot?.emptyPaddingY ?? Space.fromFloat(48)) });
        column.add(well);
        column.add(Spacer.fixed(slot?.wellGap ?? Space.fromFloat(16)));
        column.add(new Box(new BoxStyle({ foreground: slot?.emptyTitleColor ?? theme.textPrimary, content: new ContentStyle({ role: 'title', type: new TypeStyle(slot?.emptyTitleSize ?? 20, slot?.emptyTitleLineHeight ?? 26, slot?.emptyTitleWeight ?? 'semiBold', 0, TypeScaling.linear(1, Math.fround(1.3))), maxLines: 2 }) }), this.title));
        let content: any; 
        if ((content = this.content) != null) {
            column.add(Spacer.fixed(slot?.bodyGap ?? Space.fromFloat(6)));
            column.add(new Box(new BoxStyle({ foreground: slot?.emptyBodyColor ?? theme.textSecondary, content: new ContentStyle({ role: 'bodyM', maxLines: 2 }) }), content));
        }
        if (!(this.action == null) || !(this.secondaryAction == null)) {
            column.add(Spacer.fixed(slot?.actionsGap ?? Space.fromFloat(20)));
            let actions = new Row(slot?.actionSpacing ?? Space.fromFloat(8), 'start', 'center', false, null, null, { main: 'center' });
            let action: any; 
            if ((action = this.action) != null) actions.add(action);
            let secondary: any; 
            if ((secondary = this.secondaryAction) != null) actions.add(secondary);
            column.add(actions);
        }
        return column;
    }
}

