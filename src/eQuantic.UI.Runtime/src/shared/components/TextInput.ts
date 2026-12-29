import { $eq, $TextEntryKindValue, BuildContext, StatefulComponent, Text, TextEntry, UiComponent } from "../runtime-exports";
import { Field } from "./Field";
import { SdkStrings } from "./SdkStrings";
import { Focus } from "../focus-nodes";

export class TextInput extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.TextInput';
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
    declare focusNode: any;
    declare lines: number;
    declare readOnly: boolean;
    declare counter: any;

    constructor(value?: any, onChanged: any = null, title: any = null, placeholder: any = null, helper: any = null, error: any = null, leading: any = null, size: any = null, trailing: any = null, kind: any = 'text', prefix: any = null, suffix: any = null, style: any = null, semanticLabel: any = null, disabled: any = false, autofocus: any = false, obscure: any = false, focusNode: any = null, formatter: any = null, lines: any = 1, readOnly: any = false, counter: any = null, props?: any) {
        super();
        if (this.kind === undefined) this.kind = 'text';
        if (this.disabled === undefined) this.disabled = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.obscure === undefined) this.obscure = false;
        if (this.lines === undefined) this.lines = 0;
        if (this.readOnly === undefined) this.readOnly = false;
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
        this.focusNode = focusNode;
        this.formatter = formatter;
        this.lines = lines;
        this.readOnly = readOnly;
        this.counter = counter;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let named = !(!$eq.text.hasNonWhiteSpace(this.semanticLabel));
        if (this.titleHidden && !named) throw $eq.exceptions.create(['System.InvalidOperationException', 'System.SystemException', 'System.Exception'], 'A field whose title is hidden is named by its semanticLabel (a DateTimePicker\'s dateSemanticLabel): ' + 'give it one, with the words the form draws beside it, or show the title (#1609).');
        let entry = new TextEntry(this.value, this.onChanged == null ? null : (value: string) => {
            this.value = value;
            this.onChanged?.(value);
        }, named ? this.accessibleName(this.semanticLabel!) : null, this.placeholder, this.disabled, this.obscure, null, !(TextInput.drawn(this.error) == null), null, this.kind, this.formatter, null, false, this.lines, false, this.readOnly);
        let focused = new Focus(entry, this.focusNode, this.autofocus, null, !this.disabled);
        let hint: any; 
        return new Field(focused, this.title, TextInput.drawn(this.helper) ?? new Text(''), this.error, this.leading, this.trailing, TextInput.affix(this.prefix), TextInput.affix(this.suffix), (($0) => (($0 != null && $0.length > 0) && (hint = $0, true)))(this.placeholder) ? new Text(hint) : null, this.counter, null, this.disabled, this.readOnly, this.titleHidden, this.size, this.style, !named, this.lines > 1);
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
        this.focusNode = fresh.focusNode;
        this.lines = fresh.lines;
        this.readOnly = fresh.readOnly;
        this.counter = fresh.counter;
    }

    static drawn(node: any) {
        let text: any; 
        return (node instanceof Text && (text = node, true)) && (!$eq.text.hasNonWhiteSpace(text.plainContent)) ? null : node;
    }

    static affix(text: any) {
        return (text != null && text.length > 0) ? new Text(text) : null;
    }

    accessibleName(label: string) {
        let affixes = (this.prefix ?? '') + ((($0) => ($0 != null && $0.length > 0))(this.prefix) && (($0) => ($0 != null && $0.length > 0))(this.suffix) ? ' ' : '') + (this.suffix ?? '');
        return affixes.length > 0 ? SdkStrings.namedWithAffixes(label, affixes) : label;
    }
}

