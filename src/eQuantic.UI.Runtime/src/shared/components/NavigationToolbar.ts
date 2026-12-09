import { $eq, Box, BoxStyle, EdgeInsets, Flexible, NavigationTheme, Row, SizeValue, Spacer, Text, TypeStyle, VisualNode } from "../runtime-exports";

export class NavigationToolbar {
    constructor(theme: any, slot: NavigationTheme | null, leading: VisualNode | null, actions: VisualNode[] | null) {
        this._theme = null;
        this._slot = null;
        this._leading = null;
        this._actions = null;
        this._theme = theme;
        this._slot = slot;
        this._leading = leading;
        this._actions = actions;
    }

    _theme!: any;
    _slot!: NavigationTheme | null;
    _leading!: VisualNode | null;
    _actions!: VisualNode[] | null;

    title(content: string) {
        return new Text(content, 'title', this._slot?.titleColor ?? this._theme.textPrimary, 1, null, false, false, null, 0, { headingLevel: 1, styleOverride: new TypeStyle(this._slot?.titleSize ?? 20, this._slot?.titleLineHeight ?? 26, this._slot?.titleWeight ?? 'semiBold', 0, Math.fround(1.3)) });
    }

    build(title: VisualNode | null) {
        let row = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, cross: 'center' });
        let leading: any; 
        if ((leading = this._leading) != null) row.add(leading);
        if (title == null) {
            row.add(new Spacer());
        } else {
            let titleGap = this._slot?.titleGap ?? 8;
            let titlePad = new Box(new BoxStyle({ padding: new EdgeInsets(this._leading == null ? this._slot?.titleInset ?? 12 : titleGap, 0, titleGap, 0) }), title);
            row.add(new Flexible(titlePad));
        }
        let actions: any; 
        if ((actions = this._actions) != null) {
            for (const action of $eq.collections.sequenceWalk(actions)) row.add(action);
        }
        return row;
    }

    toString(): string {
        return 'eQuantic.UI.Components.NavigationToolbar';
    }
}

