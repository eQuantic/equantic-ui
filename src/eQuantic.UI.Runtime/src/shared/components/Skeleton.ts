import { $eq, Box, BoxStyle, Brush, BuildContext, Color, ColorToken, Curve, Flexible, GradientLine, GradientStop, LoopMotion, PartStyle, ProgressTheme, Row, SizeValue, StatelessComponent } from "../runtime-exports";

export class Skeleton extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Skeleton';
    declare shape: string;
    declare width: number;
    declare height: number;
    declare style: any;

    constructor(shape?: any, width?: any, height: any = 0, style: any = null, props?: any) {
        super();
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
        let slot = ProgressTheme.merge(ProgressTheme.merge(ProgressTheme.default, theme.progress), this.style)!;
        let look = (() => { const $s = this.shape; if ($s === 'line') return slot.skeletonLine; if ($s === 'circle') return slot.skeletonCircle; return slot.skeleton; })() ?? new PartStyle();
        let placeholder = look.applyTo(new BoxStyle({ width: this.width, height: (() => { const $s = this.shape; if ($s === 'line') return SizeValue.hug; if ($s === 'circle') return SizeValue.fromFloat(this.width); return SizeValue.fromFloat(this.height > 0 ? this.height : this.width); })(), clip: true }), theme);
        let height = placeholder.height;
        let highlight = slot.skeletonGlint?.resolve(theme) ?? new ColorToken(Color.transparent);
        let glint = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, height: height });
        glint.add(new Flexible(new Box(new BoxStyle({ height: height, background: Brush.linear(GradientLine.fromGradientDirection('toRight'), [GradientStop.fromColorToken(new ColorToken(Color.transparent)), GradientStop.fromColorToken(highlight)]) })), 1));
        glint.add(new Flexible(new Box(new BoxStyle({ height: height, background: Brush.linear(GradientLine.fromGradientDirection('toRight'), [GradientStop.fromColorToken(highlight), GradientStop.fromColorToken(new ColorToken(Color.transparent))]) })), 1));
        let shimmer = $eq.nullable.value(slot.shimmer!);
        return new Box(placeholder, new LoopMotion(glint, 'slideX', -1, 1, shimmer.durationMs, $eq.equals(shimmer.curve, Curve.linear) ? null : shimmer.curve, 'restart', 0, true));
    }
}

