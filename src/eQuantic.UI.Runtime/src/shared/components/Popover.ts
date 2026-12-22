import { $AnchorPlacementValue, Anchored, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, MenuTheme, Space, StatelessComponent, VisualNode } from "../runtime-exports";

export class Popover extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Popover';
    declare trigger: VisualNode;
    declare content: VisualNode;
    declare open: boolean;
    declare onDismiss: (() => void) | null;
    declare style: any;
    declare placement: $AnchorPlacementValue;

    constructor(trigger?: any, content?: any, open?: any, onDismiss: any = null, style: any = null, placement: any = 'bottomStart', props?: any) {
        super();
        if (trigger !== undefined) this.trigger = trigger;
        if (content !== undefined) this.content = content;
        if (open !== undefined) this.open = open;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (style !== undefined) this.style = style;
        if (placement !== undefined) this.placement = placement;
        if (this.open === undefined) this.open = false;
        if (this.placement === undefined) this.placement = 'bottomStart';
        this.placement = placement;
        this.trigger = trigger;
        this.content = content;
        this.open = open;
        this.onDismiss = onDismiss;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = MenuTheme.merge(theme.menu, this.style);
        let panel = new Box(new BoxStyle({ background: theme.surface, cornerRadius: new CornerRadii(theme.shape(slot?.panelShape ?? 'medium')), borderWidth: slot?.panelBorderWidth ?? 1, borderColor: theme.border, elevation: slot?.panelElevation ?? 2, padding: slot?.popoverPadding ?? EdgeInsets.all(Space.fromFloat(12)) }), this.content);
        if (context.inFlow) return panel;
        return new Anchored(this.trigger, panel, this.placement, null, null, this.open, this.onDismiss);
    }
}

