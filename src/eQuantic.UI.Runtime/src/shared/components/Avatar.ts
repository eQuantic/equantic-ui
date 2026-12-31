import { $SizeVariantValue, $VariantValue, BadgeTheme, Border, Box, BoxStyle, BuildContext, ContentStyle, CornerRadii, Icon, IconGlyph, Image, Positioned, Sizing, Stack, StatelessComponent, Text, TypeScaling, TypeStyle, VisualNode, VisualNodeExtensions } from "../runtime-exports";
import { box as $eq$box } from "../../utils/box";
import { create as $eq$exceptions$create, raise as $eq$exceptions$raise, typeInitialization as $eq$exceptions$typeInitialization } from "../../utils/exceptions";
import { intRem as $eq$num$intRem } from "../../utils/overflow";
import { roundSingle as $eq$math$roundSingle } from "../../utils/rounding";

export class Avatar extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.Avatar';
    declare child: any;
    declare imageSource: any;
    declare size: $SizeVariantValue;
    declare name: any;
    declare status: string;
    declare style: any;
    static $slots: any = null;
    static $failure: any = null;

    static $init(): any {
        if (Avatar.$slots === null) {
            if (Avatar.$failure !== null) throw Avatar.$failure;
            let $slots: any = Avatar.$slots = {};
            try {
                $slots.tintPalette = null;
                $slots.tintPalette = ['primary', 'success', 'info', 'warning', 'destructive'];
            } catch ($error) {
                Avatar.$slots = null;
                throw Avatar.$failure = $eq$exceptions$typeInitialization('eQuantic.UI.Components.Avatar', $error);
            }
        }
        return Avatar.$slots;
    }

    static get tintPalette(): $VariantValue[] {
        return Avatar.$init().tintPalette;
    }

    static set tintPalette(value: $VariantValue[]) {
        Avatar.$init().tintPalette = value;
    }

    constructor(child: any = null, size: any = 'medium', name: any = null, style: any = null, imageSource: any = null, status: any = 'none', props?: any) {
        super();
        if (this.size === undefined) this.size = 'small';
        if (this.status === undefined) this.status = 'none';
        this.imageSource = imageSource;
        this.status = status;
        this.child = child;
        this.size = size;
        this.name = name;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let theme = context.theme;
        let slot = BadgeTheme.merge(theme.badge, this.style);
        let side = this.sideIn(theme);
        let labelSize = slot?.avatarLabelSize?.of(this.size) ?? Sizing.avatarInitials(this.size);
        let source: any; 
        if ((source = this.imageSource) != null) {
            let photo = new Image(source, side, side, 'cover', this.name ?? '', null, new CornerRadii(theme.shape('full')));
            return this.status === 'none' ? photo : this.withStatusDot(photo, side, theme);
        }
        let text: any; 
        let seed = this.name ?? ((($0) => ($0 instanceof Text && (text = $0, true)))(this.child) ? text.plainContent : '');
        let tint = theme.colors(Avatar.tintPalette[$eq$num$intRem(seed.length, Avatar.tintPalette.length)]);
        let drawn = (($0) => ($0 instanceof Text && $0.plainContent != null && $0.plainContent.length === 0))(this.child) ? null : this.child;
        let hasInitials = !(drawn == null);
        let glyphSize = slot?.avatarGlyphSize?.of(this.size) ?? (() => { const $s = this.size; if ($s === 'xSmall') return 16; if ($s === 'small') return 16; if ($s === 'medium') return 20; if ($s === 'large') return 24; if ($s === 'xLarge') return 32; return $eq$exceptions$raise($eq$exceptions$create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A size an avatar has no glyph for.', { paramName: 'Size', actualValue: $eq$box(this.size, 'eQuantic.UI.Primitives.SizeVariant', { names: ['Small', 'Medium', 'Large', 'XLarge', 'XSmall'], keys: ['small', 'medium', 'large', 'xLarge', 'xSmall'], values: [0, 1, 2, 3, 4], flags: false, digits: 2, unsigned: true }) })); })();
        let child: any; 
        let face = (child = drawn) != null ? new Box(new BoxStyle({ maxWidth: side, foreground: tint.onSubtle, content: new ContentStyle({ role: 'caption', type: new TypeStyle(labelSize, labelSize, slot?.avatarLabelWeight ?? 'semiBold', 0, TypeScaling.linear(1, Math.fround(1.3))), maxLines: 1 }) }), child) : new Icon(IconGlyph.fromIcons('person'), glyphSize, slot?.avatarGlyphColor ?? theme.textMuted);
        let content = VisualNodeExtensions.centered(face);
        let circle = new Box(new BoxStyle({ width: side, height: side, background: hasInitials ? tint.subtle : slot?.avatarFill ?? theme.surfaceSubtle, cornerRadius: new CornerRadii(theme.shape('full')) }), content);
        return this.status === 'none' ? circle : this.withStatusDot(circle, side, theme);
    }

    sideIn(theme: any) {
        return BadgeTheme.merge(theme.badge, this.style)?.avatarSize?.of(this.size) ?? Sizing.avatar(this.size);
    }

    withStatusDot(face: VisualNode, side: number, theme: any) {
        let slot = BadgeTheme.merge(theme.badge, this.style);
        let dotSide = $eq$math$roundSingle(Math.fround(side / Math.fround(3.3)));
        let dotFill = this.status === 'online' ? theme.colors('success').base : slot?.offlineColor ?? theme.textMuted;
        let dot = new Box(new BoxStyle({ width: dotSide, height: dotSide, background: dotFill, cornerRadius: new CornerRadii(theme.shape('full')), border: new Border(slot?.ringWidth ?? 2, slot?.ringColor ?? theme.surface) }));
        let stack = new Stack();
        stack.add(face);
        let $n4: any; let $n5: any; let $n6: any; 
        stack.add(new Positioned(($n4 = dot, $n5 = 0, $n6 = 0, $n4), null, $n6, $n5));
        return stack;
    }
}

