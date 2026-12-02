import { $eq, Box, BoxStyle, BuildContext, Button, Column, CornerRadii, DialogAction, EdgeInsets, KeyChord, ModalTheme, Overlay, Presence, Pressable, Row, SdkStrings, Shortcut, SizeValue, Stack, StatelessComponent, Text, VisualNode } from "../runtime-exports";

export class Dialog extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Dialog';
    declare title: string;
    declare body: string;
    declare actions: DialogAction[];
    declare dismissible: boolean;
    declare onDismiss: (() => void) | null;
    declare style: any;

    constructor(title?: any, body?: any, actions?: any, dismissible: any = false, onDismiss: any = null, style: any = null, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (body !== undefined) this.body = body;
        if (actions !== undefined) this.actions = actions;
        if (dismissible !== undefined) this.dismissible = dismissible;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (style !== undefined) this.style = style;
        if (this.dismissible === undefined) this.dismissible = false;
        if ((($0) => ($0 === 0 || $0 > 2))(actions.length)) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A Dialog carries 1-2 actions — a third means an ActionSheet or a screen (spec C2).', { paramName: 'actions' });
        this.title = title;
        this.body = body;
        this.actions = actions;
        this.dismissible = dismissible;
        this.onDismiss = onDismiss;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ModalTheme.merge(theme.modal, this.style);
        let content = new Column(slot?.dialogTextGap ?? 8);
        content.add(new Text(this.title, 'title'));
        content.add(new Text(this.body, 'bodyM', theme.textSecondary, 6));
        let actions = new Row(slot?.dialogActionGap ?? 8, 'start', 'center', false, null, null, { main: 'end' });
        let safe = (this.actions.find((action) => action.variant === 'ghost') ?? null);
        for (const action of this.actions) {
            actions.add(new Button(VisualNode.fromString(action.label), action.variant, 'medium', action.onPressed, null, { initialFocus: (action === safe) }));
        }
        let body = new Column(slot?.dialogGap ?? 20, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        body.add(content);
        body.add(actions);
        let scrim = new Pressable(new Box(new BoxStyle({ width: SizeValue.fill, height: SizeValue.fill, background: theme.scrim })), this.dismissible ? this.onDismiss : null, { disabled: !this.dismissible, label: SdkStrings.dismiss });
        let elevated = new Box(new BoxStyle({ width: SizeValue.fill, maxWidth: slot?.dialogMaxWidth ?? 480, background: theme.surface, cornerRadius: new CornerRadii(theme.shape(slot?.dialogShape ?? 'extraLarge')), elevation: slot?.dialogElevation ?? 5, padding: slot?.dialogPadding ?? EdgeInsets.all(20) }), body);
        if (context.inFlow) return elevated;
        let centering = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'center', cross: 'center', padding: EdgeInsets.symmetric(slot?.dialogGutter ?? 24, 0) });
        centering.add(elevated);
        let layers = new Stack('topStart', { width: SizeValue.fill, height: SizeValue.fill });
        layers.add(scrim);
        layers.add(centering);
        let layer = new Overlay(new Presence(layers), { label: this.title, alert: $eq.query.any(this.actions, (action) => action.variant === 'destructive') });
        let escape: any; 
        return this.dismissible && (escape = this.onDismiss) != null ? new Shortcut(layer, KeyChord.escape, escape) : layer;
    }
}

