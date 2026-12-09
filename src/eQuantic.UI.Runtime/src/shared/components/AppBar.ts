import { $eq, Box, BoxStyle, BuildContext, ContentStyle, EdgeInsets, Flexible, MergeSemantics, NavigationTheme, Row, SizeValue, StatelessComponent, TypeStyle, VisualNode } from "../runtime-exports";

export class AppBar extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.AppBar';
    declare title: VisualNode;
    declare style: any;
    declare leading: any;
    declare actions: any;
    declare scrolled: boolean;

    constructor(title?: any, leading: any = null, actions: any = null, style: any = null, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (leading !== undefined) this.leading = leading;
        if (actions !== undefined) this.actions = actions;
        if (style !== undefined) this.style = style;
        if (this.scrolled === undefined) this.scrolled = false;
        this.title = title;
        this.leading = leading;
        this.actions = actions;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = NavigationTheme.merge(theme.navigation, this.style);
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, cross: 'center' });
        let leading: any; 
        if ((leading = this.leading) != null) row.add(leading);
        let titleType = new TypeStyle(slot?.titleSize ?? 20, slot?.titleLineHeight ?? 26, slot?.titleWeight ?? 'semiBold', 0, Math.fround(1.3));
        let titleGap = slot?.titleGap ?? 8;
        let titlePad = new Box(new BoxStyle({ padding: new EdgeInsets(this.leading == null ? slot?.titleInset ?? 12 : titleGap, 0, titleGap, 0), content: new ContentStyle({ role: 'title', type: titleType, maxLines: 1 }) }), new MergeSemantics(this.title, 1));
        row.add(new Flexible(titlePad));
        let actions: any; 
        if ((actions = this.actions) != null) {
            for (const action of $eq.collections.sequenceWalk(actions)) row.add(action);
        }
        return new Box(new BoxStyle({ width: SizeValue.fill, height: slot?.appBarHeight ?? 56, padding: EdgeInsets.symmetric(slot?.appBarPaddingX ?? 4, 0), foreground: slot?.titleColor ?? theme.textPrimary, content: new ContentStyle({ iconSize: 24 }), background: this.scrolled ? slot?.background ?? theme.surface : null, elevation: this.scrolled ? slot?.scrolledElevation ?? 2 : 0 }), row);
    }
}

