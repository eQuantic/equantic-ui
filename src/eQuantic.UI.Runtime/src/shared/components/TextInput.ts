import { $eq, $SizeVariantValue, $TextEntryKindValue, Box, BoxStyle, BuildContext, Column, ContentStyle, CornerRadii, DescriptionPart, EdgeInsets, Flexible, InputTheme, LabelPart, LiveRegion, Row, SizeValue, StatefulComponent, Text, TextEntry, UiComponent, VisualNode } from "../runtime-exports";
import { ControlMetrics$height } from "./ControlMetrics$height";
import { SdkStrings } from "./SdkStrings";
import { Focus } from "../focus-nodes";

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
    declare size: $SizeVariantValue;
    declare kind: $TextEntryKindValue;
    declare prefix: any;
    declare suffix: any;
    declare formatter: any;
    declare style: any;
    declare disabled: boolean;
    declare autofocus: boolean;
    declare obscure: boolean;
    declare focusNode: any;
    declare lines: number;

    constructor(value?: any, onChanged: any = null, title: any = null, placeholder: any = null, helper: any = null, error: any = null, leading: any = null, size: any = 'large', trailing: any = null, kind: any = 'text', prefix: any = null, suffix: any = null, style: any = null, semanticLabel: any = null, disabled: any = false, autofocus: any = false, obscure: any = false, focusNode: any = null, formatter: any = null, lines: any = 1, props?: any) {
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
        if (focusNode !== undefined) this.focusNode = focusNode;
        if (formatter !== undefined) this.formatter = formatter;
        if (lines !== undefined) this.lines = lines;
        if (this.size === undefined) this.size = 'small';
        if (this.kind === undefined) this.kind = 'text';
        if (this.disabled === undefined) this.disabled = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.obscure === undefined) this.obscure = false;
        if (this.lines === undefined) this.lines = 0;
        this.value = value;
        this.onChanged = onChanged;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.placeholder = placeholder;
        this.helper = helper;
        this.error = error;
        this.leading = leading;
        this.trailing = trailing;
        this.size = TextInput.sizeOf(size);
        this.kind = kind;
        this.prefix = prefix;
        this.suffix = suffix;
        this.style = style;
        this.disabled = disabled;
        this.autofocus = autofocus;
        this.obscure = obscure;
        this.focusNode = focusNode;
        this.formatter = formatter;
        this.lines = TextInput.linesOf(lines, obscure);
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(context: BuildContext) {
        let named = !(!$eq.text.hasNonWhiteSpace(this.semanticLabel));
        if (this.titleHidden && !named) throw $eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A field whose title is hidden is named by its semanticLabel (a DateTimePicker\'s dateSemanticLabel): ' + 'give it one, with the words the form draws beside it, or show the title (#1609).');
        let theme = context.theme;
        let slot = InputTheme.merge(theme.input, this.style);
        let height = ControlMetrics$height(context, this.size, (slot?.controls ?? null));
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
        let several = this.lines > 1;
        let line = theme.type('bodyL').scaledLineHeight(context.typeScale);
        let cell = Math.max(Math.fround(height - Math.fround(2 * borderWidth)), Math.fround(line + Math.fround(2 * Math.fround(Math.max(restBorder, focusBorder) - borderWidth))));
        let row = several ? new Row(slot?.gap ?? 10, 'start', 'center', false, null, null, { cross: 'start' }) : new Row(slot?.gap ?? 10, 'start', 'center', false, null, null, { height: SizeValue.fill, cross: 'center' });
        let leading: any; 
        if ((leading = this.leading) != null) {
            row.add(TextInput.beside(new Box(new BoxStyle({ foreground: theme.textMuted, content: new ContentStyle({ iconSize: slot?.iconSize ?? 20 }) }), leading), several, cell));
        }
        let prefix: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (prefix = $0, true)))(this.prefix)) row.add(TextInput.beside(TextInput.affix(prefix, theme), several, cell));
        let entry = new TextEntry(this.value, this.onChanged == null ? null : (value: string) => {
            this.value = value;
            this.onChanged?.(value);
        }, named ? this.accessibleName(this.semanticLabel!) : null, this.placeholder, this.disabled, this.obscure, null, hasError, null, this.kind, this.formatter, 'bodyL', false, this.lines);
        let focusable = new Focus(several ? new Box(new BoxStyle({ width: SizeValue.fill, padding: EdgeInsets.symmetric(0, Math.fround(Math.fround(cell - line) / 2)) }), entry) : entry, this.focusNode, this.autofocus, (focused: boolean) => this.setState(() => this._focused = focused), !this.disabled);
        row.add(new Flexible(focusable, 1));
        let suffix: any; 
        if ((($0) => (($0 != null && $0.length > 0) && (suffix = $0, true)))(this.suffix)) row.add(TextInput.beside(TextInput.affix(suffix, theme), several, cell));
        let trailing: any; 
        if ((trailing = this.trailing) != null) {
            row.add(TextInput.beside(trailing, several, cell));
        }
        let container = new Box(new BoxStyle({ width: SizeValue.fill, height: several ? SizeValue.hug : SizeValue.fromFloat(height), minHeight: several ? height : 0, background: this.disabled ? slot?.disabledFill ?? theme.surfaceSubtle : slot?.fill ?? theme.surface, cornerRadius: new CornerRadii(slot?.radius ?? theme.shape('medium')), borderWidth: borderWidth, borderColor: borderColor, padding: EdgeInsets.symmetric(paddingX, 0) }), row);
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

    static sizeOf(size: $SizeVariantValue) {
        return size !== 'small' ? size : $eq.exceptions.raise($eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A text field has no Small size: text and padding cannot fit 32dp (spec B9).', { paramName: 'size' }));
    }

    static linesOf(lines: number, obscure: boolean) {
        if (lines < 1) throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A text field has one line at least.', { paramName: 'lines' });
        if (lines > 1 && obscure) throw $eq.exceptions.create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A field that hides what is typed has one line: no target hides several.', { paramName: 'lines' });
        return lines;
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
        this.focusNode = fresh.focusNode;
        this.lines = fresh.lines;
    }

    static drawn(node: any) {
        let text: any; 
        return (node instanceof Text && (text = node, true)) && (!$eq.text.hasNonWhiteSpace(text.plainContent)) ? null : node;
    }

    static beside(node: VisualNode, several: boolean, cell: number) {
        if (!several) return node;
        let beside = new Row(0, 'start', 'center', false, null, null, { height: cell, cross: 'center' });
        beside.add(node);
        return beside;
    }

    static affix(text: string, theme: any) {
        return new Text(text, 'bodyL', theme.textMuted, 1);
    }

    accessibleName(label: string) {
        let affixes = (this.prefix ?? '') + ((($0) => ($0 != null && $0.length > 0))(this.prefix) && (($0) => ($0 != null && $0.length > 0))(this.suffix) ? ' ' : '') + (this.suffix ?? '');
        return affixes.length > 0 ? SdkStrings.namedWithAffixes(label, affixes) : label;
    }
}

