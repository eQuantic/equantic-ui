import { Box, BoxStyle, BuildContext, EdgeInsets, NavigationTheme, SizeValue, StatelessComponent, StyleDiff, VisualNode } from "../runtime-exports";
import { NavigationToolbar } from "./NavigationToolbar";

export class AppBar extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.AppBar';
    declare title: VisualNode;
    declare style: any;
    declare leading: any;
    declare actions: any;
    declare headingLevel: number;

    constructor(title?: any, leading: any = null, actions: any = null, style: any = null, headingLevel: any = 1, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (leading !== undefined) this.leading = leading;
        if (actions !== undefined) this.actions = actions;
        if (style !== undefined) this.style = style;
        if (headingLevel !== undefined) this.headingLevel = headingLevel;
        if (this.headingLevel === undefined) this.headingLevel = 0;
        this.title = title;
        this.leading = leading;
        this.actions = actions;
        this.style = style;
        this.headingLevel = NavigationToolbar.level(headingLevel);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = NavigationTheme.merge(theme.navigation, this.style);
        let toolbar = new NavigationToolbar(theme, slot, this.leading, this.actions, this.headingLevel);
        let row = toolbar.build(this.title);
        return new Box(new BoxStyle({ width: SizeValue.fill, height: slot?.appBarHeight ?? 56, padding: EdgeInsets.symmetric(slot?.appBarPaddingX ?? 4, 0), foreground: toolbar.ink, content: toolbar.contents, scrolled: new StyleDiff({ background: slot?.background ?? theme.surface, elevation: slot?.scrolledElevation ?? 2 }) }), row);
    }
}

