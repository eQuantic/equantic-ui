import { $IconsValue, $VariantValue, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, Flexible, Icon, IconGlyph, LiveRegion, NoticeTheme, Pressable, Row, SizeValue, StatelessComponent, TypeScaling, TypeStyle, VisualNode } from "../runtime-exports";
import { SdkStrings } from "./SdkStrings";

export class Banner extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Banner';
    declare status: $VariantValue;
    declare title: VisualNode;
    declare content: any;
    declare primaryAction: any;
    declare secondaryAction: any;
    declare onDismiss: (() => void) | null;
    declare style: any;

    constructor(status?: any, title?: any, content: any = null, style: any = null, primaryAction: any = null, secondaryAction: any = null, onDismiss: any = null, props?: any) {
        super();
        if (status !== undefined) this.status = status;
        if (title !== undefined) this.title = title;
        if (content !== undefined) this.content = content;
        if (style !== undefined) this.style = style;
        if (primaryAction !== undefined) this.primaryAction = primaryAction;
        if (secondaryAction !== undefined) this.secondaryAction = secondaryAction;
        if (onDismiss !== undefined) this.onDismiss = onDismiss;
        if (this.status === undefined) this.status = 'primary';
        this.primaryAction = primaryAction;
        this.secondaryAction = secondaryAction;
        this.onDismiss = onDismiss;
        this.status = status;
        this.title = title;
        this.content = content;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let tint = context.theme.colors(this.status);
        let slot = NoticeTheme.merge(context.theme.notice, this.style);
        let textSize = slot?.bannerTextSize ?? 13;
        let lineHeight = slot?.bannerLineHeight ?? 18;
        let glyph: $IconsValue = (() => { const $s = this.status; if ($s === 'success') return 'checkCircle'; if ($s === 'warning') return 'warning'; if ($s === 'destructive') return 'error'; return 'info'; })();
        let column = new Column(slot?.bannerGap ?? 4);
        column.add(new Box(new BoxStyle({ foreground: tint.onSubtle, content: new ContentStyle({ role: 'caption', type: new TypeStyle(textSize, lineHeight, slot?.bannerTitleWeight ?? 'semiBold', 0, TypeScaling.linear(1, Math.fround(1.3))), maxLines: 2 }) }), this.title));
        let lead: any; 
        if ((lead = this.content) != null) {
            column.add(new Box(new BoxStyle({ foreground: tint.onSubtle, content: new ContentStyle({ role: 'caption', type: new TypeStyle(textSize, lineHeight, slot?.bannerBodyWeight ?? 'regular', 0, TypeScaling.linear(1, Math.fround(1.3))), maxLines: 4 }) }), lead));
        }
        if (this.primaryAction != null || this.secondaryAction != null) {
            let actions = new Row(8);
            if (this.primaryAction != null) actions.add(this.primaryAction);
            if (this.secondaryAction != null) actions.add(this.secondaryAction);
            column.add(actions);
        }
        let content = new Row(slot?.bannerIconGap ?? 10, 'start', 'center', false, null, null, { cross: 'start' });
        content.add(new Icon(IconGlyph.fromIcons(glyph), 20, tint.onSubtle));
        content.add(new Flexible(column));
        if (this.onDismiss != null) {
            content.add(new Pressable(new Icon(IconGlyph.fromIcons('close'), 20, tint.onSubtle), this.onDismiss, { label: SdkStrings.dismiss }));
        }
        let surface = new Box(new BoxStyle({ width: SizeValue.fill, padding: slot?.bannerPadding ?? new EdgeInsets(14, 12, 14, 12), background: tint.subtle, cornerRadius: new CornerRadii(context.theme.shape(slot?.bannerShape ?? 'large')) }), content);
        return new LiveRegion(surface, { urgency: (($0) => ($0 === 'warning' || $0 === 'destructive'))(this.status) ? 'assertive' : 'polite' });
    }
}

