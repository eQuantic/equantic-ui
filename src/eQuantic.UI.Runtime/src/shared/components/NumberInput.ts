import { $eq, $SizeVariantValue, BuildContext, StatefulComponent, UiComponent, VisualNode } from "../runtime-exports";
import { NumberEntry } from "./NumberEntry";
import { SdkStrings } from "./SdkStrings";
import { TextInput } from "./TextInput";

export class NumberInput extends StatefulComponent {
    static $typeId = 'eQuantic.UI.Components.NumberInput';
    _entry: NumberEntry;
    declare value: any;
    declare onChanged: ((int: number | null) => void) | null;
    declare title: any;
    declare semanticLabel: any;
    declare unit: string;
    declare min: any;
    declare max: any;
    declare placeholder: any;
    declare helper: any;
    declare error: any;
    declare size: $SizeVariantValue;
    declare style: any;
    declare disabled: boolean;

    constructor(value?: any, onChanged?: any, title?: any, unit: any = '', min: any = null, max: any = null, placeholder: any = null, helper: any = null, error: any = null, size: any = 'large', style: any = null, semanticLabel: any = null, disabled: any = false, props?: any) {
        super();
        if (value !== undefined) this.value = value;
        if (onChanged !== undefined) this.onChanged = onChanged;
        if (title !== undefined) this.title = title;
        if (unit !== undefined) this.unit = unit;
        if (min !== undefined) this.min = min;
        if (max !== undefined) this.max = max;
        if (placeholder !== undefined) this.placeholder = placeholder;
        if (helper !== undefined) this.helper = helper;
        if (error !== undefined) this.error = error;
        if (size !== undefined) this.size = size;
        if (style !== undefined) this.style = style;
        if (semanticLabel !== undefined) this.semanticLabel = semanticLabel;
        if (disabled !== undefined) this.disabled = disabled;
        if (this.size === undefined) this.size = 'small';
        if (this.disabled === undefined) this.disabled = false;
        if (size === 'small') throw $eq.exceptions.create(['System.ArgumentOutOfRangeException', 'System.ArgumentException', 'System.SystemException', 'System.Exception'], 'A text field has no Small size: text and padding cannot fit 32dp (spec B9).', { paramName: 'size' });
        this.value = value;
        this.onChanged = onChanged;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.disabled = disabled;
        this.unit = unit;
        this.min = min;
        this.max = max;
        this.placeholder = placeholder;
        this.helper = helper;
        this.error = error;
        this.size = size;
        this.style = style;
        this._entry = new NumberEntry(NumberInput.read, NumberInput.write, NumberInput.expected, $eq.delegates.bound(this, this.withUnit));
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let shown = this._entry.shown((($v) => $v == null ? null : $eq.num.long($v))(this.value));
        let error = this.error ?? VisualNode.fromString(this._entry.complaint((($v) => $v == null ? null : $eq.num.long($v))(this.min), (($v) => $v == null ? null : $eq.num.long($v))(this.max)));
        return new TextInput(shown, this.onChanged == null ? null : $eq.delegates.bound(this, this.type), this.title, this.placeholder, this.helper, error, null, this.size, null, (($0) => ($0 != null && $0 >= 0))(this.min) ? 'number' : 'signedNumber', null, this.unit.length > 0 ? this.unit : null, this.style, this.semanticLabel, this.disabled, false, false, $eq.delegates.bound(this, this.focus));
    }

    adoptConfig(next: UiComponent) {
        let fresh: any; 
        if (!((next instanceof NumberInput && (fresh = next, true)))) return;
        this._entry.adopt((($v) => $v == null ? null : $eq.num.long($v))(this.value), (($v) => $v == null ? null : $eq.num.long($v))(fresh.value));
        this.value = fresh.value;
        this.onChanged = fresh.onChanged;
        this.title = fresh.title;
        this.semanticLabel = fresh.semanticLabel;
        this.unit = fresh.unit;
        this.min = fresh.min;
        this.max = fresh.max;
        this.placeholder = fresh.placeholder;
        this.helper = fresh.helper;
        this.error = fresh.error;
        this.size = fresh.size;
        this.style = fresh.style;
        this.disabled = fresh.disabled;
    }

    type(text: string) {
        if ($eq.text.trim(text).length === 0) this.onChanged?.(null); else { let number: any; if ((number = this._entry.takes(text, (($v) => $v == null ? null : $eq.num.long($v))(this.min), (($v) => $v == null ? null : $eq.num.long($v))(this.max))) != null) this.onChanged?.(Number(BigInt.asIntN(32, number))); }
        this.setState(() => this._entry.typing = text);
    }

    focus(focused: boolean) {
        if (!focused && this._entry.settles((($v) => $v == null ? null : $eq.num.long($v))(this.min), (($v) => $v == null ? null : $eq.num.long($v))(this.max))) this.setState(() => this._entry.typing = null);
    }

    static write(number: bigint) {
        return $eq.text.format(number, 'N0');
    }

    static expected() {
        return SdkStrings.wholeNumberExpected(NumberInput.write(12n));
    }

    withUnit(number: bigint) {
        return this.unit.length > 0 ? SdkStrings.valueWithUnit(NumberInput.write(number), this.unit) : NumberInput.write(number);
    }

    static read(typed: string) {
        let number: any; 
        return ((number = $eq.num.intTryParse($eq.text.trim(typed), 'int', 7)) !== undefined || ((number = 0), false)) ? $eq.num.long(number) : null;
    }
}

