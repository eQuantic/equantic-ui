import { $eq, Box, BoxStyle, BuildContext, EdgeInsets, NavigationTheme, NavigationToolbar, SizeValue, StatelessComponent, StyleDiff } from "../runtime-exports";

export class AppBar extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.AppBar';
    declare title: string;
    declare style: any;
    declare leading: any;
    declare $actions: any;

    get actions() {
        return this.$actions;
    }

    set actions(value) {
        this.$actions = (value != null && $eq.collections.count(value) > 3) ? $eq.exceptions.raise($eq.exceptions.create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'AppBar takes at most 3 actions (spec B3) — overflow belongs in an ActionSheet.', { paramName: 'Actions' })) : value;
    }

    constructor(title?: any, style: any = null, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (style !== undefined) this.style = style;
        this.$actions = null!;
        this.title = title;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = NavigationTheme.merge(theme.navigation, this.style);
        let toolbar = new NavigationToolbar(theme, slot, this.leading, this.actions);
        let row = toolbar.build(toolbar.title(this.title));
        return new Box(new BoxStyle({ width: SizeValue.fill, height: slot?.appBarHeight ?? 56, padding: EdgeInsets.symmetric(slot?.appBarPaddingX ?? 4, 0), scrolled: new StyleDiff({ background: slot?.background ?? theme.surface, elevation: slot?.scrolledElevation ?? 2 }) }), row);
    }
}

