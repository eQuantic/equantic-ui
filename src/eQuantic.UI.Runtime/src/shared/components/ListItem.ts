import { Box, BoxStyle, BuildContext, Column, ContentStyle, EdgeInsets, Flexible, Icon, ListTheme, Pressable, Row, SizeValue, StatelessComponent, StyleDiff, TypeStyle, VisualNode } from "../runtime-exports";
import { Avatar } from "./Avatar";

export class ListItem extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.ListItem';
    declare title: VisualNode;
    declare subtitle: any;
    declare onPressed: (() => void) | null;
    declare disabled: boolean;
    declare leading: any;
    declare leadingWidth: number;
    declare trailing: any;
    declare selected: boolean;
    declare subtitleLines: number;
    declare style: any;

    constructor(title?: any, subtitle: any = null, onPressed: any = null, style: any = null, leading: any = null, trailing: any = null, leadingWidth: any = 24, subtitleLines: any = 1, selected: any = false, disabled: any = false, props?: any) {
        super();
        if (title !== undefined) this.title = title;
        if (subtitle !== undefined) this.subtitle = subtitle;
        if (onPressed !== undefined) this.onPressed = onPressed;
        if (style !== undefined) this.style = style;
        if (leading !== undefined) this.leading = leading;
        if (trailing !== undefined) this.trailing = trailing;
        if (leadingWidth !== undefined) this.leadingWidth = leadingWidth;
        if (subtitleLines !== undefined) this.subtitleLines = subtitleLines;
        if (selected !== undefined) this.selected = selected;
        if (disabled !== undefined) this.disabled = disabled;
        if (this.disabled === undefined) this.disabled = false;
        if (this.leadingWidth === undefined) this.leadingWidth = 0;
        if (this.selected === undefined) this.selected = false;
        if (this.subtitleLines === undefined) this.subtitleLines = 0;
        this.title = title;
        this.subtitle = subtitle;
        this.onPressed = onPressed;
        this.style = style;
        this.leading = leading;
        this.trailing = trailing;
        this.leadingWidth = leadingWidth;
        this.subtitleLines = subtitleLines;
        this.selected = selected;
        this.disabled = disabled;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = ListTheme.merge(theme.list, this.style);
        let quietFill = slot?.quietFill ?? theme.surfaceSubtle;
        let content = new Column(slot?.textGap ?? 2);
        content.add(new Box(new BoxStyle({ foreground: slot?.titleColor ?? theme.textPrimary, content: new ContentStyle({ role: 'bodyM', type: new TypeStyle(slot?.titleSize ?? 15, slot?.titleLineHeight ?? 20, slot?.titleWeight ?? 'medium', 0, Math.fround(1.3)), maxLines: 1 }) }), this.title));
        let subtitle: any; 
        if ((subtitle = this.subtitle) != null) {
            content.add(new Box(new BoxStyle({ foreground: slot?.subtitleColor ?? theme.textSecondary, content: new ContentStyle({ role: 'caption', maxLines: this.subtitleLines >= 2 ? 2 : 1 }) }), subtitle));
        }
        let row = new Row(slot?.itemGap ?? 12, 'start', 'center', false, null, null, { width: SizeValue.fill, cross: 'center', padding: EdgeInsets.symmetric(slot?.itemPaddingX ?? 16, slot?.itemPaddingY ?? 8) });
        let leading: any; 
        if ((leading = this.leading) != null) row.add(leading);
        row.add(new Flexible(content));
        let trailing: any; 
        if ((trailing = this.trailing) != null) row.add(trailing);
        let body = new Box(new BoxStyle({ width: SizeValue.fill, minHeight: this.minHeight(slot), background: this.selected ? theme.colors('primary').subtle : null, hover: this.onPressed == null || this.selected ? null : new StyleDiff({ background: quietFill }), pressed: this.onPressed == null || this.selected ? null : new StyleDiff({ background: quietFill }) }), row);
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; 
        return this.onPressed == null ? body : new Pressable(($n0 = body, $n1 = this.disabled ? null : this.onPressed, $n2 = this.disabled, $n3 = this.selected ? 'destination' : 'button', $n4 = this.selected ? true : null, $n0), $n1, null, $n4, $n2, null, $n3);
    }

    minHeight(slot: any) {
        return this.subtitle == null ? slot?.itemHeight ?? 52 : this.subtitleLines >= 2 ? slot?.threeLineItemHeight ?? 88 : slot?.twoLineItemHeight ?? 68;
    }

    contentInset(theme: any) {
        let slot = ListTheme.merge(theme.list, this.style);
        let padding = slot?.itemPaddingX ?? 16;
        return this.leading == null ? padding : Math.fround(Math.fround(padding + ListItem.slotWidth(this.leading, this.leadingWidth, theme)) + (slot?.itemGap ?? 12));
    }

    static slotWidth(leading: VisualNode, declared: number, theme: any) {
        return (() => { const $s = leading; if ($s instanceof Icon) { const icon = $s; return icon.size ?? 24; } if ($s instanceof Avatar) { const avatar = $s; return avatar.sideIn(theme); } return declared; })();
    }
}

