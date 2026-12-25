import { Box, BoxStyle, BuildContext, Column, CornerRadii, DragDismiss, EdgeInsets, KeyChord, ModalTheme, Presence, Pressable, Row, Shortcut, SizeValue, Stack, StatelessComponent, VisualNode } from "../runtime-exports";
import { SdkStrings } from "./SdkStrings";
import { Overlay } from "../overlay-nodes";

export class BottomSheet extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.BottomSheet';
    declare content: VisualNode;
    declare onDismiss: (() => void) | null;
    declare dismissible: boolean;
    declare label: any;
    declare fill: any;
    declare style: any;

    constructor(content?: any, onDismiss: any = null, dismissible: any = true, label: any = null, style: any = null, props?: any) {
        super();
        if (content !== undefined) this.content = content;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (dismissible !== undefined) this.dismissible = dismissible;
        if (label !== undefined) this.label = label;
        if (style !== undefined) this.style = style;
        if (this.dismissible === undefined) this.dismissible = false;
        this.content = content;
        this.onDismiss = onDismiss;
        this.dismissible = dismissible;
        this.label = label;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ModalTheme.merge(theme.modal, this.style);
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        let scrim = new Pressable(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: theme.scrim })), $n1 = this.dismissible ? this.onDismiss : null, $n2 = !this.dismissible, $n3 = SdkStrings.dismiss, $n0), $n1, $n3, null, $n2);
        let body = new Column(slot?.bottomSheetGap ?? 12, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'stretch' });
        let handleRow = new Row(0, 'start', 'center', false, null, null, { width: SizeValue.fill, main: 'center' });
        handleRow.add(new Box(new BoxStyle({ width: slot?.handleWidth ?? 32, height: slot?.handleHeight ?? 4, background: slot?.handleColor ?? theme.borderStrong, cornerRadius: new CornerRadii(999) })));
        body.add(handleRow);
        body.add(this.content);
        let radius = theme.shape(slot?.bottomSheetShape ?? 'extraLarge');
        let sheet = new Box(new BoxStyle({ width: SizeValue.fill, background: this.fill ?? theme.surface, cornerRadius: new CornerRadii(radius, radius, 0, 0), elevation: slot?.bottomSheetElevation ?? 4, padding: slot?.bottomSheetPadding ?? new EdgeInsets(20, 12, 20, 24) }), body);
        if (context.inFlow) return sheet;
        let anchor = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'end' });
        let sheetNode = this.dismissible ? new DragDismiss(sheet, this.onDismiss) : sheet;
        anchor.add(new Presence(sheetNode, 'slideUp'));
        let layers = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        layers.add(new Presence(scrim));
        layers.add(anchor);
        let layer = new Overlay(layers, true, this.label);
        let escape: any; 
        return this.dismissible && (escape = this.onDismiss) != null ? new Shortcut(layer, KeyChord.escape, escape) : layer;
    }
}

