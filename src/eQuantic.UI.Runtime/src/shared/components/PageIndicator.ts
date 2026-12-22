import { $eq, $VariantValue, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, Motion, NavigationTheme, Pressable, Row, SizeValue, Space, StatelessComponent, Text, TransitionSpec, VisualNode } from "../runtime-exports";

export class PageIndicator extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.PageIndicator';
    static maxDots: number = 8;
    declare count: number;
    declare currentIndex: number;
    declare onSelected: ((int: number) => void) | null;
    declare style: any;
    declare variant: $VariantValue;

    constructor(count?: any, currentIndex?: any, onSelected: any = null, style: any = null, variant: any = 'primary', props?: any) {
        super();
        if (count !== undefined) this.count = count;
        if (currentIndex !== undefined) this.currentIndex = currentIndex;
        if (onSelected !== undefined) this.onSelected = onSelected;
        if (style !== undefined) this.style = style;
        if (variant !== undefined) this.variant = variant;
        if (this.count === undefined) this.count = 0;
        if (this.currentIndex === undefined) this.currentIndex = 0;
        if (this.variant === undefined) this.variant = 'primary';
        this.variant = variant;
        this.count = count;
        this.currentIndex = currentIndex;
        this.onSelected = onSelected;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let active = theme.colors(this.variant).base;
        let label = `Page ${$eq.text.format(this.currentIndex + 1 | 0, null, undefined, undefined, 'int32')} of ${$eq.text.format(this.count, null, undefined, undefined, 'int32')}`;
        let slot = NavigationTheme.merge(theme.navigation, this.style);
        if (this.count > PageIndicator.maxDots) {
            return new Text(label, 'caption', slot?.pageColor ?? theme.textSecondary, 1, null, false, false, null, 0, false, false, null, null, null, { tabular: true });
        }
        let dotSize = slot?.dotSize ?? 6;
        let row = new Row(slot?.dotGap ?? 4, 'start', 'center', false, null, null, { cross: 'center' });
        for (let i = 0; i < this.count; i = i + 1 | 0) {
            let index = i;
            let current = index === this.currentIndex;
            let dot = new Box(new BoxStyle({ width: current ? slot?.currentDotWidth ?? 18 : dotSize, height: dotSize, background: current ? active : slot?.dotColor ?? theme.borderStrong, cornerRadius: new CornerRadii(slot?.dotRadius ?? theme.shape('full')), transition: TransitionSpec.of(1 | 32, Motion.state) }));
            row.add(this.onSelected == null ? dot : new Pressable(PageIndicator.hitPadded(dot), () => this.onSelected!(index), { label: `Page ${$eq.text.format(index + 1 | 0, null, undefined, undefined, 'int32')}`, selected: current }));
        }
        return row;
    }

    static hitPadded(dot: VisualNode) {
        let centered = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center' });
        centered.add(dot);
        return new Box(new BoxStyle({ height: 48, padding: EdgeInsets.symmetric(Space.fromFloat(4), Space.fromFloat(0)) }), centered);
    }
}

