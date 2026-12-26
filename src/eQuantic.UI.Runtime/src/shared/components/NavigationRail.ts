import { $eq, $MainAlignValue, Box, BoxStyle, Brush, BuildContext, Column, ContentStyle, CornerRadii, EdgeInsets, NavigationTheme, Pressable, SizeValue, StatelessComponent, StyleDiff, Text, TypeScaling, TypeStyle, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { Badge } from "./Badge";
import { NavItem } from "./NavItem";

export class NavigationRail extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.NavigationRail';
    declare $items: NavItem[];

    get items() {
        return this.$items;
    }

    set items(value) {
        this.$items = (($0) => ($0 < 3 || $0 > 7))($eq.collections.count(value)) ? $eq.exceptions.raise($eq.exceptions.create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'NavigationRail takes 3-7 destinations (spec B4): 2 → Tabs, 8+ → Drawer.', { paramName: 'Items' })) : value;
    }

    declare selected: number;
    declare onSelect: ((int: number) => void) | null;
    declare style: any;
    declare destinationBuilder: ((value: number) => VisualNode) | null;
    declare leading: any;
    declare alignment: $MainAlignValue;

    constructor(items?: any, selected?: any, onSelect: any = null, style: any = null, destinationBuilder: any = null, leading: any = null, props?: any) {
        super();
        if (items !== undefined) this.items = items;
        if (selected !== undefined) this.selected = selected;
        if (onSelect !== undefined) this.onSelect = onSelect;
        if (style !== undefined) this.style = style;
        if (destinationBuilder !== undefined) this.destinationBuilder = destinationBuilder;
        if (leading !== undefined) this.leading = leading;
        if (this.selected === undefined) this.selected = 0;
        if (this.alignment === undefined) this.alignment = 'start';
        this.$items = null!;
        this.items = items;
        this.selected = selected;
        this.onSelect = onSelect;
        this.style = style;
        this.destinationBuilder = destinationBuilder;
        this.leading = leading;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let primary = theme.colors('primary');
        let slot = NavigationTheme.merge(theme.navigation, this.style);
        let gap = slot?.railGap ?? 8;
        let destinations = new Column(gap, 'start', 'stretch', false, null, null, { width: SizeValue.fill, cross: 'center' });
        for (let i = 0; i < $eq.collections.count(this.items); i = i + 1 | 0) {
            let item = $eq.collections.item(this.items, i);
            let isActive = i === this.selected;
            let index = i;
            let icon = isActive ? item.selectedIcon ?? item.icon : item.icon;
            let tint = isActive ? primary.onSubtle : slot?.inactiveColor ?? theme.textMuted;
            let iconNode = item.badgeCount > 0 ? Badge.over(icon, item.badgeCount) : icon;
            let pill = new Box(new BoxStyle({ foreground: tint, content: new ContentStyle({ iconSize: slot?.railIconSize ?? 20 }), width: slot?.railPillWidth ?? 52, height: slot?.railPillHeight ?? 30, background: isActive ? Brush.fromColorToken(primary.subtle) : null, cornerRadius: new CornerRadii(slot?.pillRadius ?? theme.shape('full')), pressed: isActive ? null : new StyleDiff({ background: primary.subtle.withOpacity(slot?.pillPressOpacity ?? Math.fround(0.4)) }) }), VisualNodeExtensions.centered(iconNode));
            let column = new Column(slot?.pillLabelGap ?? 2, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: slot?.railItemHeight ?? 56, main: 'center', cross: 'center' });
            column.add(pill);
            let type = isActive ? new TypeStyle(slot?.railSelectedLabelSize ?? 12, slot?.railSelectedLabelLineHeight ?? 16, slot?.railSelectedLabelWeight ?? 'bold', 0, TypeScaling.linear(1, Math.fround(1.3))) : null;
            let builder: any; 
            if ((builder = this.destinationBuilder) != null) column.add(new Box(new BoxStyle({ foreground: tint, content: new ContentStyle({ role: 'caption', type: type, maxLines: 1 }) }), builder(index))); else column.add(new Text(item.label, 'caption', tint, 1, null, false, false, null, 0, false, false, null, null, null, { styleOverride: type }));
            destinations.add(new Pressable(column, this.onSelect == null ? null : () => this.onSelect!(index), { label: item.label, role: 'destination', selected: isActive }));
        }
        let rail = new Column(gap, 'start', 'stretch', false, null, null, { width: SizeValue.fill, height: SizeValue.fill, cross: 'center', main: this.alignment });
        let leading: any; 
        if ((leading = this.leading) != null) rail.add(leading);
        rail.add(destinations);
        return new Box(new BoxStyle({ width: slot?.railWidth ?? 80, height: SizeValue.fill, padding: EdgeInsets.symmetric(0, slot?.railPaddingY ?? 12), background: slot?.background ?? theme.surface, borderWidth: slot?.railBorderWidth ?? 1, borderColor: slot?.railBorderColor ?? theme.border, borderSides: 2 }), rail);
    }
}

