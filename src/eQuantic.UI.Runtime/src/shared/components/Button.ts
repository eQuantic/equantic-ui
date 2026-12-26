import { $SizeVariantValue, $VariantValue, Box, BoxStyle, BuildContext, ButtonTheme, ContentStyle, ControlsTheme, EdgeInsets, PartStyle, Pressable, Row, SizeValue, Sizing, Spinner, StatelessComponent, VariantStyles, VisualNode } from "../runtime-exports";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$gap } from "./ControlMetrics$gap";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$laid } from "./ControlMetrics$laid";
import { ControlMetrics$outlineWidth } from "./ControlMetrics$outlineWidth";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";

export class Button extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Button';
    declare child: VisualNode;
    declare variant: $VariantValue;
    declare size: any;
    declare onPressed: (() => void) | null;
    declare style: any;
    declare disabled: boolean;
    declare expand: boolean;
    declare leading: any;
    declare loading: boolean;

    constructor(child?: any, variant: any = 'primary', size: any = null, onPressed: any = null, style: any = null, leading: any = null, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (variant !== undefined) this.variant = variant;
        if (size !== undefined) this.size = size;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (leading !== undefined) this.leading = leading;
        if (this.variant === undefined) this.variant = 'primary';
        if (this.disabled === undefined) this.disabled = false;
        if (this.expand === undefined) this.expand = false;
        if (this.loading === undefined) this.loading = false;
        this.child = child;
        this.leading = leading;
        this.variant = variant;
        this.size = size;
        this.onPressed = onPressed;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = theme.button;
        let own = ButtonTheme.default;
        let floor = (slot === own) ? null : own;
        let ladder = ControlsTheme.merge((slot?.controls ?? null), (this.style?.controls ?? null));
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'medium', ladder, (floor?.controls ?? null));
        let height = ControlMetrics$height(context, size, ladder, (floor?.controls ?? null));
        let padX = ControlMetrics$paddingX(context, size, ladder, (floor?.controls ?? null));
        let gap = ControlMetrics$gap(context, size, ladder, (floor?.controls ?? null));
        let outline = ControlMetrics$outlineWidth(context, size, ladder, (floor?.controls ?? null));
        let laid: PartStyle | null = null;
        if (!(floor == null)) laid = this.laid(context, size, floor.controls, floor.container, laid);
        laid = ControlMetrics$laid(context, size, theme.controls, laid);
        laid = this.laid(context, size, (slot?.controls ?? null), (slot?.container ?? null), laid);
        laid = this.laid(context, size, (this.style?.controls ?? null), (this.style?.container ?? null), laid);
        let look = laid ?? new PartStyle();
        let wide: any; 
        if ((wide = outline) != null) look = look.withOutlineWidth(wide);
        let iconSize = look.iconSize ?? Sizing.icon(size);
        let lead = VariantStyles.lookOf(own.icon, (slot?.icon ?? null), this.variant);
        let myIcon: any; 
        if ((myIcon = (this.style?.icon ?? null)) != null) lead = PartStyle.merge(lead, myIcon.of(this.variant))!;
        let inert = this.disabled || this.loading;
        let content = new Row(gap, 'start', 'center', false, null, null, { height: SizeValue.fill, main: 'center', cross: 'center' });
        let leading = this.loading ? new Spinner(lead.iconSize ?? iconSize) : this.leading;
        if (!(leading == null)) content.add(lead.statesNothing() ? leading : new Box(lead.applyTo(new BoxStyle(), theme, this.variant, inert), leading));
        content.add(this.child);
        let container = new Box(look.applyTo(new BoxStyle({ height: height, width: this.expand ? SizeValue.fill : SizeValue.hug, minWidth: this.style?.minWidth ?? (slot?.minWidth ?? (own.minWidth ?? 64)), padding: EdgeInsets.symmetric(padX, 0), content: new ContentStyle({ maxLines: 1, iconSize: iconSize }) }), theme, this.variant, inert), content);
        return new Pressable(container, inert ? null : this.onPressed, { disabled: inert });
    }

    laid(context: BuildContext, size: $SizeVariantValue, ladder: any, kinds: any, under: any) {
        let look = ControlMetrics$laid(context, size, ladder, under);
        return kinds == null ? look : PartStyle.merge(look, kinds.of(this.variant));
    }
}

