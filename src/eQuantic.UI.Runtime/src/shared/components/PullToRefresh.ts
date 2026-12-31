import { Box, BoxStyle, BuildContext, Draggable, Positioned, ProgressTheme, Row, SizeValue, Spinner, Stack, StatelessComponent, VisualNode } from "../runtime-exports";
import { SelectionParts$needsABox } from "./SelectionParts$needsABox";

export class PullToRefresh extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.PullToRefresh';
    declare child: VisualNode;
    declare onRefresh: (() => void) | null;
    declare refreshing: boolean;
    declare style: any;

    constructor(child?: any, onRefresh: any = null, style: any = null, props?: any) {
        super();
        if (this.refreshing === undefined) this.refreshing = false;
        this.child = child;
        this.onRefresh = onRefresh;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ProgressTheme.merge(ProgressTheme.merge(ProgressTheme.default, theme.progress), this.style)!;
        let threshold = slot.refreshThreshold ?? 0;
        let indicator = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: threshold, main: 'center', cross: 'center' });
        let look = (slot.refreshSpinner!).applyTo(new BoxStyle(), theme, 'primary');
        let spinner: VisualNode = new Spinner(look.content?.iconSize ?? 20, look.foreground);
        if (SelectionParts$needsABox(look)) spinner = PullToRefresh.framed(look, spinner);
        let surface: any; 
        if ((surface = slot.refreshSurface) != null && !surface.statesNothing()) spinner = PullToRefresh.framed(surface.applyTo(new BoxStyle(), theme, 'primary'), spinner);
        indicator.add(spinner);
        let content = new Box(new BoxStyle({ width: SizeValue.fill, background: theme.background }), this.child);
        let stack = new Stack();
        stack.add(new Positioned(indicator, 0, 0, null, 0));
        stack.add(new Draggable(content, (offset: number) => {
            if (offset >= threshold) this.onRefresh?.();
        }, 'vertical', 0, threshold, this.refreshing || context.inFlow ? threshold : 0));
        return new Box(new BoxStyle({ width: SizeValue.fill, clip: true }), stack);
    }

    static framed(look: BoxStyle, child: VisualNode) {
        let wide = look.width.kind !== 'hug';
        let high = look.height.kind !== 'hug';
        if (!wide && !high) return new Box(look, child);
        let middle = new Row(0, 'start', 'center', false, null, null, { width: wide ? SizeValue.fill : SizeValue.hug, height: high ? SizeValue.fill : SizeValue.hug, main: 'center', cross: 'center' });
        middle.add(child);
        return new Box(look, middle);
    }
}

