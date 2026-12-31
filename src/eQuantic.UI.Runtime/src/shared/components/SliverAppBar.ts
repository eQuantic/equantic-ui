import { $CollapseModeValue, Box, BoxStyle, Column, EdgeInsets, Flexible, NavigationTheme, Pinned, SizeValue, Space, Stack, StyleDiff, Transform2D, VisualNode } from "../runtime-exports";
import { FlexibleSpaceBar } from "./FlexibleSpaceBar";
import { NavigationToolbar } from "./NavigationToolbar";
import { SliverConstraints } from "./SliverConstraints";
import { SliverContext } from "./SliverContext";
import { SliverPersistentHeader } from "./SliverPersistentHeader";
import { box as $eq$box } from "../../utils/box";
import { create as $eq$exceptions$create } from "../../utils/exceptions";
import { Sliver } from "./Sliver";

export class SliverAppBar extends Sliver {
    constructor(title: VisualNode | null = null, leading: VisualNode | null = null, actions: VisualNode[] | null = null, flexibleSpace: FlexibleSpaceBar | null = null, expandedHeight: number = 0, pinned: boolean = false, style: NavigationTheme | null = null, headingLevel: number = 1) {
        super();
        this.title = null;
        this.leading = null;
        this.actions = null;
        this.flexibleSpace = null;
        this.expandedHeight = 0;
        this.pinned = false;
        this.style = null;
        this.headingLevel = 0;
        if (!(expandedHeight >= 0)) throw $eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A bar\'s height is zero or more.', { paramName: 'expandedHeight', actualValue: $eq$box(expandedHeight, 'System.Single') });
        this.title = title;
        this.leading = leading;
        this.actions = actions;
        this.flexibleSpace = flexibleSpace;
        this.expandedHeight = expandedHeight;
        this.pinned = pinned;
        this.style = style;
        this.headingLevel = NavigationToolbar.level(headingLevel);
    }

    title!: VisualNode | null;
    leading!: VisualNode | null;
    actions!: VisualNode[] | null;
    flexibleSpace!: FlexibleSpaceBar | null;
    expandedHeight!: number;
    pinned!: boolean;
    style!: NavigationTheme | null;
    headingLevel!: number;
    static titleInsetWithLeading: number = 72;
    static titleInset: number = 16;
    static titleBottom: number = 16;

    layout(constraints: SliverConstraints, context: SliverContext) {
        let toolbar = SliverAppBar.toolbarHeight(this.slot(context));
        return SliverPersistentHeader.geometryFor(Math.max(this.expandedHeight, toolbar), toolbar, this.pinned, constraints);
    }

    build(constraints: SliverConstraints, context: SliverContext) {
        let slot = this.slot(context);
        let toolbarHeight = SliverAppBar.toolbarHeight(slot);
        let height = Math.max(this.expandedHeight, toolbarHeight);
        let collapse = Math.fround(height - toolbarHeight);
        let geometry = SliverPersistentHeader.geometryFor(height, toolbarHeight, this.pinned, constraints);
        if (geometry.lastBuilt < geometry.firstBuilt) return SliverPersistentHeader.gap(height);
        let theme = context.theme;
        let toolbar = new NavigationToolbar(theme, slot, this.leading, this.actions, this.headingLevel);
        let flexibleSpace = collapse > 0 ? this.flexibleSpace : null;
        let stack = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        let background: any; 
        if (!(flexibleSpace == null) && (background = flexibleSpace.background) != null) {
            stack.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, clip: true }), new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, collapsed: SliverAppBar.backgroundLook(flexibleSpace.collapseMode, collapse) }), background)));
        }
        let column = new Column(undefined, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fixed(height) });
        column.add(new Pinned(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(toolbarHeight), padding: EdgeInsets.symmetric(Space.fromFloat(slot?.appBarPaddingX ?? 4), Space.fromFloat(0)) }), toolbar.build(flexibleSpace == null ? this.title : null)), constraints.overlap));
        let title: any; 
        if (!(flexibleSpace == null) && (title = this.title) != null) column.add(new Flexible(this.expandedTitle(toolbar, title, flexibleSpace.expandedTitleScale)));
        stack.add(column);
        let bar = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(height), foreground: toolbar.ink, content: toolbar.contents, background: slot?.background ?? theme.surface, collapsed: new StyleDiff({ elevation: slot?.scrolledElevation ?? 2 }) }), stack);
        return SliverPersistentHeader.hold(bar, height, toolbarHeight, this.pinned, constraints);
    }

    slot(context: SliverContext) {
        return NavigationTheme.merge(context.theme.navigation, this.style);
    }

    static toolbarHeight(slot: NavigationTheme | null) {
        return slot?.appBarHeight ?? 56;
    }

    expandedTitle(toolbar: NavigationToolbar, title: VisualNode, scale: number) {
        let shift = Math.fround(Math.fround(scale - 1) / 2);
        let scaled = new Box(new BoxStyle({ transform: Transform2D.scale(scale).withFractionalTranslate(shift, -shift), collapsed: new StyleDiff({ transform: Transform2D.scale(1) }), content: toolbar.titleLook }), toolbar.heading(title));
        let padded = new Box(new BoxStyle({ padding: new EdgeInsets(this.leading == null ? SliverAppBar.titleInset : SliverAppBar.titleInsetWithLeading, 0, 0, SliverAppBar.titleBottom) }), scaled);
        let region = new Stack('bottomStart', { width: SizeValue.fill, height: SizeValue.fill });
        region.add(padded);
        return region;
    }

    static backgroundLook(mode: $CollapseModeValue, collapse: number) {
        return (() => { const $s = mode; if ($s === 'pin') return new StyleDiff({ opacity: 0 }); if ($s === 'none') return new StyleDiff({ opacity: 0, transform: Transform2D.translate(0, collapse) }); return new StyleDiff({ opacity: 0, transform: Transform2D.translate(0, Math.fround(collapse * 0.75)) }); })();
    }

    toString(): string {
        return 'eQuantic.UI.Components.SliverAppBar';
    }
}

