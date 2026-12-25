import { $eq, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, KeyChord, LabelPart, ModalTheme, Presence, Pressable, Row, Shortcut, SizeValue, Stack, StatelessComponent, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { DialogAction } from "./DialogAction";
import { SdkStrings } from "./SdkStrings";
import { Focus } from "../focus-nodes";
import { Overlay } from "../overlay-nodes";

export class Dialog extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Dialog';
    declare title: VisualNode;
    declare content: VisualNode;
    declare actions: DialogAction[];
    declare dismissible: boolean;
    declare onDismiss: (() => void) | null;
    declare style: any;

    constructor(title?: any, content?: any, actions?: any, dismissible: any = false, onDismiss: any = null, style: any = null, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (content !== undefined) this.content = content;
        if (actions !== undefined) this.actions = actions;
        if (dismissible !== undefined) this.dismissible = dismissible;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (style !== undefined) this.style = style;
        if (this.dismissible === undefined) this.dismissible = false;
        if ((($0) => ($0 === 0 || $0 > 2))(actions.length)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A Dialog carries 1-2 actions — a third means an ActionSheet or a screen (spec C2).', { paramName: 'actions' });
        this.title = title;
        this.content = content;
        this.actions = actions;
        this.dismissible = dismissible;
        this.onDismiss = onDismiss;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ModalTheme.merge(theme.modal, this.style);
        let title: VisualNode = new Box(new BoxStyle({ content: new ContentStyle({ role: 'title' }) }), this.title);
        if (!context.inFlow) title = new LabelPart(title, true);
        let texts = new Column(slot?.dialogTextGap ?? 8);
        texts.add(title);
        texts.add(new Box(new BoxStyle({ foreground: theme.textSecondary, content: new ContentStyle({ role: 'bodyM', maxLines: 6 }) }), this.content));
        let actions = new Row(slot?.dialogActionGap ?? 8, 'start', 'center', false, null, null, { main: 'end' });
        let safe = context.inFlow ? null : (this.actions.find((action) => action.variant === 'ghost') ?? null);
        for (const action of this.actions) {
            let button = new Button(action.child, action.variant, 'medium', action.onPressed);
            actions.add((action === safe) ? new Focus(button, null, true) : button);
        }
        let body = new Column(slot?.dialogGap ?? 20, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        body.add(texts);
        body.add(actions);
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        let scrim = new Pressable(($n0 = new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: theme.scrim })), $n1 = this.dismissible ? this.onDismiss : null, $n2 = !this.dismissible, $n3 = SdkStrings.dismiss, $n0), $n1, $n3, null, $n2);
        let elevated = new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: slot?.dialogMaxWidth ?? 480, background: theme.surface, cornerRadius: new CornerRadii(theme.shape(slot?.dialogShape ?? 'extraLarge')), elevation: slot?.dialogElevation ?? 5, padding: slot?.dialogPadding ?? EdgeInsets.all(20) }), body);
        if (context.inFlow) return elevated;
        let centering = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center', padding: EdgeInsets.symmetric(slot?.dialogGutter ?? 24, 0) });
        centering.add(elevated);
        let layers = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        layers.add(scrim);
        layers.add(centering);
        let layer = new Overlay(new Presence(layers), true, null, $eq.query.any(this.actions, (action) => action.variant === 'destructive'));
        let escape: any; 
        return this.dismissible && (escape = this.onDismiss) != null ? new Shortcut(layer, KeyChord.escape, escape) : layer;
    }
}

