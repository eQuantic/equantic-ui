import { $VariantValue, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, LiveRegion, NoticeTheme, Overlay, Presence, Pressable, Row, SizeValue, Space, StatelessComponent, VisualNode } from "../runtime-exports";

export class Toast extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Toast';
    declare content: VisualNode;
    declare status: $VariantValue;
    declare action: any;
    declare onAction: (() => void) | null;
    declare style: any;

    constructor(content?: any, status: any = 'info', action: any = null, onAction: any = null, style: any = null, props?: any) {
        super();
        if (content !== undefined) this.content = content;
        if (status !== undefined) this.status = status;
        if (action !== undefined) this.action = action;
        if (onAction !== undefined) this.onAction = onAction;
        if (style !== undefined) this.style = style;
        if (this.status === undefined) this.status = 'primary';
        this.content = content;
        this.status = status;
        this.action = action;
        this.onAction = onAction;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = NoticeTheme.merge(theme.notice, this.style);
        let text = slot?.toastText ?? theme.textInverse;
        let row = new Row(slot?.toastGap ?? 12, 'start', 'center', false, null, null, { cross: 'center' });
        row.add(new Box(new BoxStyle({ width: slot?.toastDot ?? 8, height: slot?.toastDot ?? 8, background: theme.colors(this.status).base, cornerRadius: new CornerRadii(999) })));
        row.add(new Box(new BoxStyle({ foreground: text, content: new ContentStyle({ role: 'bodyM', maxLines: 2 }) }), this.content));
        let action: any; 
        if ((action = this.action) != null) {
            row.add(new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(Space.fromFloat(8), Space.fromFloat(4)), foreground: text, content: new ContentStyle({ role: 'label' }) }), action), this.onAction));
        }
        let pill = new Box(new BoxStyle({ background: slot?.toastFill ?? theme.textPrimary, cornerRadius: new CornerRadii(theme.shape(slot?.toastShape ?? 'full')), elevation: slot?.toastElevation ?? 3, padding: slot?.toastPadding ?? EdgeInsets.symmetric(Space.fromFloat(16), Space.fromFloat(12)), maxWidth: slot?.toastMaxWidth ?? 480 }), row);
        let anchor = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'end', cross: 'center', padding: slot?.toastMargin ?? EdgeInsets.symmetric(Space.fromFloat(16), Space.fromFloat(24)) });
        let announced = new LiveRegion(pill);
        anchor.add(new Presence(announced, 'slideUp'));
        return new Overlay(anchor, false);
    }
}

