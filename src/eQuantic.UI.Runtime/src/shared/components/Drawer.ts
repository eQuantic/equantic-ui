import { Box, BoxStyle, BuildContext, EdgeInsets, KeyChord, ModalTheme, Overlay, Positioned, Presence, Pressable, Shortcut, SizeValue, Space, Stack, StatelessComponent, VisualNode } from "../runtime-exports";
import { SdkStrings } from "./SdkStrings";

export class Drawer extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Drawer';
    declare content: VisualNode;
    declare open: boolean;
    declare onDismiss: (() => void) | null;
    declare edge: string;
    declare width: number;
    declare style: any;

    constructor(content?: any, open?: any, onDismiss: any = null, style: any = null, edge: any = 'start', width: any = 320, props?: any) {
        super();
        if (content !== undefined) this.content = content;
        if (open !== undefined) this.open = open;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (style !== undefined) this.style = style;
        if (edge !== undefined) this.edge = edge;
        if (width !== undefined) this.width = width;
        if (this.open === undefined) this.open = false;
        if (this.edge === undefined) this.edge = 'start';
        if (this.width === undefined) this.width = 0;
        this.edge = edge;
        this.width = width;
        this.content = content;
        this.open = open;
        this.onDismiss = onDismiss;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ModalTheme.merge(theme.modal, this.style);
        if (!this.open && !context.inFlow) return new Box();
        let layer = new Stack();
        layer.add(new Pressable(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: theme.scrim })), this.onDismiss, { label: SdkStrings.dismiss }));
        let panel = new Box(new BoxStyle({ width: this.width, height: context.inFlow ? undefined : SizeValue.fill, background: theme.surface, elevation: slot?.drawerElevation ?? 3, padding: slot?.drawerPadding ?? EdgeInsets.all(Space.fromFloat(16)) }), this.content);
        if (context.inFlow) return panel;
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        layer.add(this.edge === 'start' ? new Positioned(new Presence(panel), 0, null, 0, 0) : new Positioned(($n0 = new Presence(panel), $n1 = 0, $n2 = 0, $n3 = 0, $n0), $n1, $n3, $n2));
        let overlay = new Overlay(layer);
        let escape: any; 
        return (escape = this.onDismiss) != null ? new Shortcut(overlay, KeyChord.escape, escape) : overlay;
    }
}

