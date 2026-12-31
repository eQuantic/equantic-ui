import { Box, BoxStyle, ColorToken, ContentStyle, EdgeInsets, Flexible, MergeSemantics, NavigationTheme, Row, SizeValue, Spacer, TypeScaling, TypeStyle, VisualNode } from "../runtime-exports";
import { create as $eq$exceptions$create, raise as $eq$exceptions$raise } from "../../utils/exceptions";
import { sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";

export class NavigationToolbar {
    constructor(theme: any, slot: NavigationTheme | null, leading: VisualNode | null, actions: VisualNode[] | null, headingLevel: number) {
        this._theme = null;
        this._slot = null;
        this._leading = null;
        this._actions = null;
        this._headingLevel = 0;
        this._theme = theme;
        this._slot = slot;
        this._leading = leading;
        this._actions = actions;
        this._headingLevel = headingLevel;
    }

    _theme!: any;
    _slot!: NavigationTheme | null;
    _leading!: VisualNode | null;
    _actions!: VisualNode[] | null;
    _headingLevel!: number;

    get ink(): ColorToken {
        return this._slot?.titleColor ?? this._theme.textPrimary;
    }

    get contents(): ContentStyle {
        return new ContentStyle({ iconSize: 24 });
    }

    get titleLook(): ContentStyle {
        return new ContentStyle({ role: 'title', type: new TypeStyle(this._slot?.titleSize ?? 20, this._slot?.titleLineHeight ?? 26, this._slot?.titleWeight ?? 'semiBold', 0, TypeScaling.linear(1, Math.fround(1.3))), maxLines: 1 });
    }

    static level(headingLevel: number) {
        return (headingLevel >= 1 && headingLevel <= 6) ? headingLevel : $eq$exceptions$raise($eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A bar\'s title is a heading of level 1 to 6.', { paramName: 'headingLevel', actualValue: headingLevel }));
    }

    heading(title: VisualNode) {
        return new MergeSemantics(title, this._headingLevel);
    }

    build(title: VisualNode | null) {
        let row = new Row(undefined, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill });
        let leading: any; 
        if ((leading = this._leading) != null) row.add(leading);
        if (title == null) {
            row.add(new Spacer());
        } else {
            let titleGap = this._slot?.titleGap ?? 8;
            let titlePad = new Box(new BoxStyle({ padding: new EdgeInsets(this._leading == null ? this._slot?.titleInset ?? 12 : titleGap, 0, titleGap, 0), content: this.titleLook }), this.heading(title));
            row.add(new Flexible(titlePad));
        }
        let actions: any; 
        if ((actions = this._actions) != null) {
            for (const action of $eq$collections$sequenceWalk(actions)) row.add(action);
        }
        return row;
    }

    toString(): string {
        return 'eQuantic.UI.Components.NavigationToolbar';
    }
}

