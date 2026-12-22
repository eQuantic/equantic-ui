import { $eq, Box, BoxStyle, BuildContext, Draggable, Positioned, ProgressTheme, Row, SizeValue, Spinner, Stack, StatelessComponent, VisualNode } from "../runtime-exports";

export class PullToRefresh extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.PullToRefresh';
    static threshold: number = 64;
    declare child: VisualNode;
    declare onRefresh: (() => void) | null;
    declare refreshing: boolean;
    declare style: any;

    constructor(child?: any, onRefresh: any = null, style: any = null, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (onRefresh !== undefined) this.onRefresh = onRefresh;
        if (style !== undefined) this.style = style;
        if (this.refreshing === undefined) this.refreshing = false;
        this.child = child;
        this.onRefresh = onRefresh;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let indicator = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: PullToRefresh.threshold, main: 'center', cross: 'center' });
        let slot = ProgressTheme.merge(theme.progress, this.style);
        indicator.add(new Spinner(slot?.refreshSpinner ?? 20, theme.colors('primary').base));
        let content = new Box(new BoxStyle({ width: SizeValue.fill, background: theme.background }), this.child);
        let stack = new Stack();
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        stack.add(new Positioned(($n0 = indicator, $n1 = 0, $n2 = 0, $n3 = 0, $n0), $n1, $n3, null, $n2));
        stack.add(new Draggable(content, $eq.delegates.bound(this, this.onReleased), 'vertical', 0, PullToRefresh.threshold, this.refreshing || context.inFlow ? PullToRefresh.threshold : 0));
        return new Box(new BoxStyle({ width: SizeValue.fill, clip: true }), stack);
    }

    onReleased(offset: number) {
        if (offset >= PullToRefresh.threshold) this.onRefresh?.();
    }
}

