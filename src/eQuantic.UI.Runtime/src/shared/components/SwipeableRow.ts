import { $VariantValue, Box, BoxStyle, BuildContext, Column, ContentStyle, Draggable, ListTheme, Positioned, Pressable, SizeValue, Stack, StatelessComponent, VisualNode } from "../runtime-exports";

export class SwipeableRow extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.SwipeableRow';
    declare child: VisualNode;
    declare actionTitle: VisualNode;
    declare actionIcon: VisualNode;
    declare onAction: (() => void) | null;
    declare actionVariant: $VariantValue;
    declare open: boolean;
    declare onOpenChanged: ((bool: boolean) => void) | null;
    declare style: any;

    constructor(child?: any, actionTitle?: any, actionIcon?: any, onAction: any = null, style: any = null, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (actionTitle !== undefined) this.actionTitle = actionTitle;
        if (actionIcon !== undefined) this.actionIcon = actionIcon;
        if (onAction !== undefined) this.onAction = onAction;
        if (style !== undefined) this.style = style;
        if (this.actionVariant === undefined) this.actionVariant = 'destructive';
        if (this.open === undefined) this.open = false;
        this.child = child;
        this.actionTitle = actionTitle;
        this.actionIcon = actionIcon;
        this.onAction = onAction;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let colors = theme.colors(this.actionVariant);
        let slot = ListTheme.merge(theme.list, this.style);
        let actionWidth = slot?.swipeActionWidth ?? 96;
        let actionContent = new Column(slot?.swipeActionGap ?? 3, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center' });
        actionContent.add(new Box(new BoxStyle({ foreground: colors.onBase, content: new ContentStyle({ iconSize: slot?.swipeIconSize ?? 20 }) }), this.actionIcon));
        actionContent.add(new Box(new BoxStyle({ foreground: colors.onBase, content: new ContentStyle({ role: 'caption', maxLines: 1 }) }), this.actionTitle));
        let action = new Pressable(new Box(new BoxStyle({ width: actionWidth, height: SizeValue.fill, background: colors.base }), actionContent), this.onAction);
        let surface = new Box(new BoxStyle({ width: SizeValue.fill, background: slot?.swipeSurface ?? theme.surface }), this.child);
        let revealed = new Stack();
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        revealed.add(new Positioned(($n0 = action, $n1 = 0, $n2 = 0, $n3 = 0, $n0), $n1, $n3, $n2));
        revealed.add(new Draggable(surface, (offset: number) => this.onOpenChanged?.(offset <= Math.fround(-actionWidth / 2)), 'horizontal', -actionWidth, 0, this.open ? -actionWidth : 0));
        return new Box(new BoxStyle({ width: SizeValue.fill, clip: true }), revealed);
    }
}

