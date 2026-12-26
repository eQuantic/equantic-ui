import { $eq, $SizeVariantValue, $TextEntryKindValue, Border, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, DescriptionPart, EdgeInsets, Flexible, InputTheme, LabelPart, LiveRegion, Row, SizeValue, StatefulComponent, Text, TextEntry, UiComponent } from "../runtime-exports";
import { ControlMetrics$defaultSize } from "./ControlMetrics$defaultSize";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { SdkStrings } from "./SdkStrings";

export class TextInput extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.TextInput';
    _focused: boolean = false;
    _titleHidden: boolean = false;
    declare value: string;
    declare onChanged: ((string: string) => void) | null;
    declare title: any;
    declare semanticLabel: any;

    get titleHidden() {
        return this._titleHidden;
    }

    set titleHidden(value) {
        this._titleHidden = value;
    }

    declare placeholder: any;
    declare helper: any;
    declare error: any;
    declare leading: any;
    declare trailing: any;
    declare size: any;
    declare kind: $TextEntryKindValue;
    declare prefix: any;
    declare suffix: any;
    declare formatter: any;
    declare style: any;
    declare disabled: boolean;
    declare autofocus: boolean;
    declare obscure: boolean;
    declare onFocusChanged: ((bool: boolean) => void) | null;

    constructor(value?: any, onChanged: any = null, title: any = null, placeholder: any = null, helper: any = null, error: any = null, leading: any = null, size: any = null, trailing: any = null, kind: any = 'text', prefix: any = null, suffix: any = null, style: any = null, semanticLabel: any = null, disabled: any = false, autofocus: any = false, obscure: any = false, onFocusChanged: any = null, formatter: any = null, props?: any) {
        super();
        if (value !== undefined) this.value = value;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (title !== undefined) this.title = title;
        if (placeholder !== undefined) this.placeholder = placeholder;
        if (helper !== undefined) this.helper = helper;
        if (error !== undefined) this.error = error;
        if (leading !== undefined) this.leading = leading;
        if (size !== undefined) this.size = size;
        if (trailing !== undefined) this.trailing = trailing;
        if (kind !== undefined) this.kind = kind;
        if (prefix !== undefined) this.prefix = prefix;
        if (suffix !== undefined) this.suffix = suffix;
        if (style !== undefined) this.style = style;
        if (semanticLabel !== undefined) this.semanticLabel = semanticLabel;
        if (disabled !== undefined) this.disabled = disabled;
        if (autofocus !== undefined) this.autofocus = autofocus;
        if (obscure !== undefined) this.obscure = obscure;
        if (onFocusChanged !== undefined) this.onFocusChanged = onFocusChanged;
        if (formatter !== undefined) this.formatter = formatter;
        if (this.kind === undefined) this.kind = 'text';
        if (this.disabled === undefined) this.disabled = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.obscure === undefined) this.obscure = false;
        this.value = value;
        this.onChanged = onChanged;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.placeholder = placeholder;
        this.helper = helper;
        this.error = error;
        this.leading = leading;
        this.trailing = trailing;
        this.size = TextInput.fieldSize(size);
        this.kind = kind;
        this.prefix = prefix;
        this.suffix = suffix;
        this.style = style;
        this.disabled = disabled;
        this.autofocus = autofocus;
        this.obscure = obscure;
        this.onFocusChanged = onFocusChanged;
        this.formatter = formatter;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let named = !(!$eq.text.hasNonWhiteSpace(this.semanticLabel));
        if (this.titleHidden && !named) throw $eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A field whose title is hidden is named by its semanticLabel (a DateTimePicker\'s dateSemanticLabel): ' + 'give it one, with the words the form draws beside it, or show the title (#1609).');
        let theme = context.theme;
        let slot = InputTheme.merge(theme.input, this.style);
        let size: $SizeVariantValue = this.size ?? ControlMetrics$defaultSize(context, 'large', (slot?.controls ?? null));
        if ((size === 'small' || size === 'xSmall')) size = 'medium';
        let height = ControlMetrics$height(context, size, (slot?.controls ?? null));
        let title = TextInput.drawn(this.title);
        let error = TextInput.drawn(this.error);
        let hasError = !(error == null);
        let borderColor = hasError ? theme.colors('destructive').base : this._focused ? theme.colors('primary').base : slot?.borderColor ?? theme.borderStrong;
        let restBorder = slot?.borderWidth ?? 1;
        let focusBorder = slot?.focusBorderWidth ?? 2;
        let borderWidth = this._focused ? focusBorder : restBorder;
        let restPadding = slot?.paddingX ?? 14;
        let paddingX = this._focused ? Math.fround(restPadding - Math.fround(focusBorder - restBorder)) : restPadding;
        let caption = error ?? (TextInput.drawn(this.helper) ?? new Text(''));
        let row = new Row(slot?.gap ?? 10, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center' });
        let leading: any; 
        if ((leading = this.leading) != null) {
            row.add(new Box(new BoxStyle({ foreground: theme.textMuted, content: new ContentStyle({ iconSize: slot?.iconSize ?? 20 }) }), leading));
        }
        let prefix: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (prefix = $0, true)))(this.prefix)) row.add(TextInput.affix(prefix, theme));
        row.add(new Flexible(new TextEntry(this.value, this.onChanged == null ? null : (value: string) => {
            this.value = value;
            this.onChanged?.(value);
        }, named ? this.accessibleName(this.semanticLabel!) : null, this.placeholder, this.disabled, this.obscure, null, hasError, null, (focused: boolean) => {
            this.setState(() => this._focused = focused);
            this.onFocusChanged?.(focused);
        }, this.kind, this.formatter, 'bodyL', this.autofocus), 1));
        let suffix: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (suffix = $0, true)))(this.suffix)) row.add(TextInput.affix(suffix, theme));
        let trailing: any; 
        if ((trailing = this.trailing) != null) {
            row.add(trailing);
        }
        let container = new Box(new BoxStyle({ width: SizeValue.fill, height: height, background: this.disabled ? slot?.disabledFill ?? theme.surfaceSubtle : slot?.fill ?? theme.surface, cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('medium')), border: new Border(borderWidth, borderColor), padding: EdgeInsets.symmetric(paddingX, 0) }), row);
        let column = new Column(0, 'start', 'stretch', false, null, null, { width: SizeValue.fill });
        if (!(title == null) && !this.titleHidden) {
            let drawn = new Box(new BoxStyle({ foreground: theme.textSecondary, content: new ContentStyle({ role: slot?.labelRole ?? 'label' }), padding: new EdgeInsets(0, 0, 0, slot?.labelGap ?? 6) }), title);
            column.add(named ? drawn : new LabelPart(drawn));
        }
        column.add(container);
        let captionColor = hasError ? theme.colors('destructive').base : theme.textMuted;
        column.add(new DescriptionPart(new LiveRegion(new Box(new BoxStyle({ foreground: captionColor, content: new ContentStyle({ role: slot?.captionRole ?? 'caption', maxLines: 1 }), padding: new EdgeInsets(0, slot?.captionGap ?? 5, 0, 0) }), caption))));
        return column;
    }

    static fieldSize(size: any) {
        if ((size === 'small' || size === 'xSmall')) throw (($0, $1) => $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], $1, { paramName: $0 }))('size', `A text field has no Small or XSmall size: text and padding cannot fit 32dp or less (spec B9), and ${$eq.enums.text(size, { names: ['Small', 'Medium', 'Large', 'XLarge', 'XSmall'], keys: ['small', 'medium', 'large', 'xLarge', 'xSmall'], values: [0, 1, 2, 3, 4], flags: false, digits: 2, unsigned: true })} was asked for.`);
        return size;
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof TextInput && (fresh = next, true)))) return;
        this.value = fresh.value;
        this.onChanged = fresh.onChanged;
        this.title = fresh.title;
        this.semanticLabel = fresh.semanticLabel;
        this._titleHidden = fresh.titleHidden;
        this.placeholder = fresh.placeholder;
        this.helper = fresh.helper;
        this.error = fresh.error;
        this.leading = fresh.leading;
        this.trailing = fresh.trailing;
        this.size = fresh.size;
        this.kind = fresh.kind;
        this.prefix = fresh.prefix;
        this.suffix = fresh.suffix;
        this.style = fresh.style;
        this.formatter = fresh.formatter;
        this.disabled = fresh.disabled;
        this.autofocus = fresh.autofocus;
        this.obscure = fresh.obscure;
        this.onFocusChanged = fresh.onFocusChanged;
    }

    static drawn(node: any) {
        let text: any; 
        return (node instanceof Text && (text = node, true)) && (!$eq.text.hasNonWhiteSpace(text.plainContent)) ? null : node;
    }

    static affix(text: string, theme: any) {
        return new Text(text, 'bodyL', theme.textMuted, 1);
    }

    accessibleName(label: string) {
        let affixes = (this.prefix ?? '') + ((($0) => ($0 != null && $0.length > 0))(this.prefix) && (($0) => ($0 != null && $0.length > 0))(this.suffix) ? ' ' : '') + (this.suffix ?? '');
        return affixes.length > 0 ? SdkStrings.namedWithAffixes(label, affixes) : label;
    }
}

