import { $AnchorPlacementValue, Anchored, Box, BoxStyle, BuildContext, ContentStyle, CornerRadii, EdgeInsets, MenuTheme, Space, StatelessComponent, VisualNode } from "../runtime-exports";

export class Tooltip extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Tooltip';
    declare child: VisualNode;
    declare message: VisualNode;
    declare placement: $AnchorPlacementValue;
    declare style: any;

    constructor(child?: any, message?: any, style: any = null, placement: any = 'topCenter', props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (message !== undefined) this.message = message;
        if (style !== undefined) this.style = style;
        if (placement !== undefined) this.placement = placement;
        if (this.placement === undefined) this.placement = 'bottomStart';
        this.placement = placement;
        this.child = child;
        this.message = message;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = MenuTheme.merge(theme.menu, this.style);
        let pill = new Box(new BoxStyle({ background: slot?.tooltipFill ?? theme.textPrimary, cornerRadius: new CornerRadii(theme.shape(slot?.tooltipShape ?? 'small')), padding: slot?.tooltipPadding ?? EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)), foreground: slot?.tooltipText ?? theme.textInverse, content: new ContentStyle({ role: 'caption', maxLines: 1 }) }), this.message);
        return new Anchored(this.child, pill, this.placement, null, null, false, null, false, true, 'none', -1, true);
    }
}

