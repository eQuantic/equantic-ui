import { $CollapseModeValue, Box, BoxStyle, Column, EdgeInsets, Flexible, FlexibleSpaceBar, NavigationTheme, NavigationToolbar, Pinned, SizeValue, SliverConstraints, SliverContext, SliverPersistentHeader, Stack, StyleDiff, Text, Transform2D, VisualNode } from "../runtime-exports";
import { Sliver } from "./Sliver";

export class SliverAppBar extends Sliver {
    constructor(title: VisualNode | null = null, leading: VisualNode | null = null, actions: VisualNode[] | null = null, flexibleSpace: FlexibleSpaceBar | null = null, expandedHeight: number = 0, pinned: boolean = false, style: NavigationTheme | null = null) {
        super();
        this.title = null;
        this.leading = null;
        this.actions = null;
        this.flexibleSpace = null;
        this.expandedHeight = 0;
        this.pinned = false;
        this.style = null;
        this.title = title;
        this.leading = leading;
        this.actions = actions;
        this.flexibleSpace = flexibleSpace;
        this.expandedHeight = expandedHeight;
        this.pinned = pinned;
        this.style = style;
    }

    title!: VisualNode | null;
    leading!: VisualNode | null;
    actions!: VisualNode[] | null;
    flexibleSpace!: FlexibleSpaceBar | null;
    expandedHeight!: number;
    pinned!: boolean;
    style!: NavigationTheme | null;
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
        let toolbar = new NavigationToolbar(theme, slot, this.leading, this.actions);
        let plain: any; 
        let title = (($0) => (($0 instanceof Text && $0.headingLevel === 0) && (plain = $0, true)))(this.title) ? toolbar.title(plain.plainContent) : this.title;
        let flexibleSpace = this.flexibleSpace;
        let stack = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        let background: any; 
        if (!(flexibleSpace == null) && (background = flexibleSpace.background) != null) {
            stack.add(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, collapsed: SliverAppBar.backgroundLook(flexibleSpace.collapseMode, collapse) }), background));
        }
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fixed(height) });
        column.add(new Pinned(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(toolbarHeight), padding: EdgeInsets.symmetric(slot?.appBarPaddingX ?? 4, 0) }), toolbar.build(flexibleSpace == null ? title : null)), constraints.overlap));
        if (!(flexibleSpace == null) && !(title == null)) column.add(new Flexible(this.expandedTitle(title, flexibleSpace.expandedTitleScale)));
        stack.add(column);
        let bar = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fixed(height), background: slot?.background ?? theme.surface, collapsed: new StyleDiff({ elevation: slot?.scrolledElevation ?? 2 }) }), stack);
        return SliverPersistentHeader.hold(bar, height, toolbarHeight, this.pinned, constraints);
    }

    slot(context: SliverContext) {
        return NavigationTheme.merge(context.theme.navigation, this.style);
    }

    static toolbarHeight(slot: NavigationTheme | null) {
        return slot?.appBarHeight ?? 56;
    }

    expandedTitle(title: VisualNode, scale: number) {
        let shift = Math.fround(Math.fround(scale - 1) / 2);
        let scaled = new Box(new BoxStyle({ transform: Transform2D.scale(scale).withFractionalTranslate(shift, -shift), collapsed: new StyleDiff({ transform: Transform2D.scale(1) }) }), title);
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

