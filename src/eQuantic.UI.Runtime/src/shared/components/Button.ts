import { $eq, $SizeVariantValue, $VariantValue, Box, BoxStyle, BuildContext, ButtonTheme, ContentStyle, ControlsTheme, CornerRadii, EdgeInsets, PartStyle, Pressable, Row, SizeValue, Spinner, StatelessComponent, VariantStyles, VisualNode } from "../runtime-exports";
import { ControlMetrics$gap } from "./ControlMetrics$gap";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { ControlMetrics$icon } from "./ControlMetrics$icon";
import { ControlMetrics$labelSize } from "./ControlMetrics$labelSize";
import { ControlMetrics$paddingX } from "./ControlMetrics$paddingX";
import { ControlMetrics$radius } from "./ControlMetrics$radius";

export class Button extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Button';
    declare child: VisualNode;
    declare variant: $VariantValue;
    declare size: $SizeVariantValue;
    declare onPressed: (() => void) | null;
    declare style: any;
    declare disabled: boolean;
    declare expand: boolean;
    declare initialFocus: boolean;
    declare leading: any;
    declare loading: boolean;

    constructor(child?: any, variant: any = 'primary', size: any = 'medium', onPressed: any = null, style: any = null, leading: any = null, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (variant !== undefined) this.variant = variant;
        if (size !== undefined) this.size = size;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (leading !== undefined) this.leading = leading;
        if (this.variant === undefined) this.variant = 'primary';
        if (this.size === undefined) this.size = 'small';
        if (this.disabled === undefined) this.disabled = false;
        if (this.expand === undefined) this.expand = false;
        if (this.initialFocus === undefined) this.initialFocus = false;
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
        let ladder = ControlsTheme.merge(own.controls, ControlsTheme.merge((slot?.controls ?? null), (this.style?.controls ?? null)));
        let height = ControlMetrics$height(context, this.size, ladder);
        let padX = ControlMetrics$paddingX(context, this.size, ladder);
        let gap = ControlMetrics$gap(context, this.size, ladder);
        let labelSize = ControlMetrics$labelSize(context, this.size, ladder);
        let iconSize = ControlMetrics$icon(context, this.size, ladder);
        let radius = ControlMetrics$radius(context, this.size, ladder, theme.shape(this.size === 'xLarge' ? 'large' : 'medium'));
        let look = VariantStyles.lookOf(own.container, (slot?.container ?? null), this.variant);
        let mine: any; 
        if ((mine = (this.style?.container ?? null)) != null) look = PartStyle.merge(look, mine.of(this.variant))!;
        let labelType = look.type;
        let role: any; 
        if (labelType == null && (role = look.role) != null) labelType = theme.type(role);
        let typed: any; 
        if ((typed = labelType) != null) look = new PartStyle({ ...look, type: $eq.withPatch(typed, { size: labelSize, lineHeight: Math.fround($eq.math.roundSingle(Math.fround(Math.fround(labelSize * 1.25) * 2)) / 2), fluid: null }) });
        let lead = VariantStyles.lookOf(own.icon, (slot?.icon ?? null), this.variant);
        let myIcon: any; 
        if ((myIcon = (this.style?.icon ?? null)) != null) lead = PartStyle.merge(lead, myIcon.of(this.variant))!;
        let inert = this.disabled || this.loading;
        let content = new Row(gap, 'start', 'center', false, null, null, { height: SizeValue.fill, main: 'center', cross: 'center' });
        let leading = this.loading ? new Spinner(lead.iconSize ?? iconSize) : this.leading;
        if (!(leading == null)) content.add(lead.statesNothing() ? leading : new Box(lead.applyTo(new BoxStyle(), theme, this.variant, inert), leading));
        content.add(this.child);
        let container = new Box(look.applyTo(new BoxStyle({ height: height, width: this.expand ? SizeValue.fill : SizeValue.hug, minWidth: this.style?.minWidth ?? (slot?.minWidth ?? (own.minWidth ?? 64)), padding: EdgeInsets.symmetric(padX, 0), cornerRadius: new CornerRadii(radius), content: new ContentStyle({ maxLines: 1, iconSize: iconSize }) }), theme, this.variant, inert), content);
        return new Pressable(container, inert ? null : this.onPressed, { disabled: inert, initialFocus: this.initialFocus });
    }
}

