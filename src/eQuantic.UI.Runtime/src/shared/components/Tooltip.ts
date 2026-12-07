import { $AnchorPlacementValue, Anchored, Box, BoxStyle, BuildContext, CornerRadii, EdgeInsets, MenuTheme, StatelessComponent, Text, VisualNode } from "../runtime-exports";

export class Tooltip extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Tooltip';
    declare child: VisualNode;
    declare text: string;
    declare placement: $AnchorPlacementValue;
    declare style: any;

    constructor(child?: any, text?: any, style: any = null, props?: any) {
        super();
        if (child !== undefined) this.child = child;
        if (text !== undefined) this.text = text;
        if (style !== undefined) this.style = style;
        if (this.placement === undefined) this.placement = 'topCenter';
        this.child = child;
        this.text = text;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = MenuTheme.merge(theme.menu, this.style);
        let pill = new Box(new BoxStyle({ background: slot?.tooltipFill ?? theme.textPrimary, cornerRadius: new CornerRadii(theme.shape(slot?.tooltipShape ?? 'small')), padding: slot?.tooltipPadding ?? EdgeInsets.symmetric(8, 4) }), new Text(this.text, 'caption', slot?.tooltipText ?? theme.textInverse, 1));
        return new Anchored(this.child, pill, { placement: this.placement, openOnHover: true, describesAnchor: true });
    }
}

