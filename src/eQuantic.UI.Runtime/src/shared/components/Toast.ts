import { $VariantValue, Box, BoxStyle, BuildContext, Column, CornerRadii, EdgeInsets, LiveRegion, NoticeTheme, Overlay, Presence, Pressable, Row, SizeValue, StatelessComponent, Text } from "../runtime-exports";

export class Toast extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Toast';
    declare message: string;
    declare status: $VariantValue;
    declare actionLabel: any;
    declare onAction: (() => void) | null;
    declare style: any;

    constructor(message?: any, status: any = 'info', actionLabel: any = null, onAction: any = null, style: any = null, props?: any) {
        super();
        if (message !== undefined) this.message = message;
        if (status !== undefined) this.status = status;
        if (actionLabel !== undefined) this.actionLabel = actionLabel;
        if (onAction !== undefined) this.onAction = onAction;
        if (style !== undefined) this.style = style;
        if (this.status === undefined) this.status = 'primary';
        this.message = message;
        this.status = status;
        this.actionLabel = actionLabel;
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
        row.add(new Text(this.message, 'bodyM', text, 2));
        let label: any; 
        if ((label = this.actionLabel) != null) {
            row.add(new Pressable(new Box(new BoxStyle({ padding: EdgeInsets.symmetric(8, 4) }), new Text(label, 'label', text)), this.onAction, { label: label }));
        }
        let pill = new Box(new BoxStyle({ background: slot?.toastFill ?? theme.textPrimary, cornerRadius: new CornerRadii(theme.shape(slot?.toastShape ?? 'full')), elevation: slot?.toastElevation ?? 3, padding: slot?.toastPadding ?? EdgeInsets.symmetric(16, 12), maxWidth: slot?.toastMaxWidth ?? 480 }), row);
        let anchor = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, main: 'end', cross: 'center', padding: slot?.toastMargin ?? EdgeInsets.symmetric(16, 24) });
        let announced = new LiveRegion(pill);
        anchor.add(new Presence(announced, 'slideUp'));
        return new Overlay(anchor, { modal: false });
    }
}

