import { Border, Box, BoxStyle, Brush, BuildContext, Column, CornerRadii, EdgeInsets, Icon, IconGlyph, MenuTheme, Pressable, Row, SizeValue, Space, StyleDiff, Text, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { MenuItem } from "./MenuItem";
import { count as $eq$collections$count, item as $eq$collections$item } from "../../utils/collections";

export function MenuPanel$build(context: BuildContext, items: MenuItem[], open: boolean, highlight: number, choose: (int: number) => void, style: MenuTheme | null, itemBuilder: ((value: number) => VisualNode) | null) {
    let theme = context.theme;
    let slot = MenuTheme.merge(theme.menu, style);
    let list = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
    for (let i = 0; i < $eq$collections$count(items); i = i + 1 | 0) {
        let item = $eq$collections$item(items, i);
        let index = i;
        let row = new Row(slot?.itemGap ?? 8, 'start', 'center', false, null, null, { cross: 'center', width: SizeValue.fill, height: SizeValue.fill });
        let tone = item.destructive ? theme.colors('destructive').base : theme.textPrimary;
        let build: any; 
        if ((build = itemBuilder) != null) row.add(build(index)); else {
            let glyph: any; 
            if ((glyph = item.icon) != null) row.add(new Icon(IconGlyph.fromIcons(glyph), 20, item.destructive ? theme.colors('destructive').base : theme.textSecondary));
            row.add(new Text(item.label, 'bodyM', tone, 1));
        }
        let surface = new Box(new BoxStyle({ height: ControlMetrics$height(context, 'medium'), padding: slot?.itemPadding ?? EdgeInsets.symmetric(Space.fromFloat(12), Space.fromFloat(0)), width: SizeValue.fill, opacity: item.disabled ? theme.disabledOpacity : null, background: open && index === highlight && !item.disabled ? Brush.fromColorToken(theme.surfaceSubtle) : null, foreground: itemBuilder == null ? null : tone, hover: item.disabled ? null : new StyleDiff({ background: theme.surfaceSubtle }) }), row);
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; 
        list.add(new Pressable(($n0 = surface, $n1 = item.disabled ? null : () => choose(index), $n2 = item.disabled, $n3 = itemBuilder == null ? null : item.label, $n0), $n1, $n3, null, $n2, null, 'menuItem', false));
    }
    return new Box(new BoxStyle({ minWidth: slot?.menuMinWidth ?? 180, background: theme.surface, cornerRadius: new CornerRadii(theme.shape(slot?.panelShape ?? 'medium')), border: new Border(slot?.panelBorderWidth ?? 1, theme.border), elevation: slot?.panelElevation ?? 2, padding: slot?.menuPadding ?? EdgeInsets.symmetric(Space.fromFloat(0), Space.fromFloat(4)), clip: true }), list);
}

