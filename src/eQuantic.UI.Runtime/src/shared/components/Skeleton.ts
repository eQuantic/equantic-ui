import { Box, BoxStyle, Brush, BuildContext, Color, ColorToken, CornerRadii, Flexible, GradientLine, GradientStop, LoopMotion, ProgressTheme, Row, SizeValue, StatelessComponent } from "../runtime-exports";

export class Skeleton extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Skeleton';
    static shimmerDurationMs: number = 1400;
    declare shape: string;
    declare width: number;
    declare height: number;
    declare style: any;

    constructor(shape?: any, width?: any, height: any = 0, style: any = null, props?: any) {
        super();
        if (shape !== undefined) this.shape = shape;
        if (width !== undefined) this.width = width;
        if (height !== undefined) this.height = height;
        if (style !== undefined) this.style = style;
        if (this.shape === undefined) this.shape = 'line';
        if (this.width === undefined) this.width = 0;
        if (this.height === undefined) this.height = 0;
        this.shape = shape;
        this.width = width;
        this.height = height;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ProgressTheme.merge(theme.progress, this.style);
        let highlight = slot?.skeletonHighlight ?? theme.surfaceHighlight;
        let height = (() => { const $s = this.shape; if ($s === 'line') return slot?.skeletonLineHeight ?? 12; if ($s === 'circle') return this.width; return this.height > 0 ? this.height : this.width; })();
        let radius = (() => { const $s = this.shape; if ($s === 'line') return theme.shape('full'); if ($s === 'circle') return theme.shape('full'); return theme.shape(slot?.skeletonShape ?? 'medium'); })();
        let glint = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: height });
        glint.add(new Flexible(new Box(new BoxStyle({ height: height, background: Brush.linear(GradientLine.fromGradientDirection('toRight'), GradientStop.fromColorToken(new ColorToken(Color.transparent)), GradientStop.fromColorToken(highlight)) })), 1));
        glint.add(new Flexible(new Box(new BoxStyle({ height: height, background: Brush.linear(GradientLine.fromGradientDirection('toRight'), GradientStop.fromColorToken(highlight), GradientStop.fromColorToken(new ColorToken(Color.transparent))) })), 1));
        return new Box(new BoxStyle({ width: this.width, height: height, background: slot?.skeletonFill ?? theme.surfaceSubtle, cornerRadius: new CornerRadii(radius), clip: true }), new LoopMotion(glint, 'slideX', -1, 1, Skeleton.shimmerDurationMs, null, 'restart', 0, true));
    }
}

