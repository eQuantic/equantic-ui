import { $SizeVariantValue, $TextEntryKindValue, Box, BuildContext, StatelessComponent, VisualNode } from "../runtime-exports";
import { FormController } from "./FormController";
import { TextInput } from "./TextInput";

export class FormInput extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.FormInput';
    declare form: FormController;
    declare name: string;
    declare title: any;
    declare semanticLabel: any;
    declare placeholder: any;
    declare helper: any;
    declare leading: any;
    declare size: $SizeVariantValue;
    declare kind: $TextEntryKindValue;
    declare prefix: any;
    declare suffix: any;
    declare style: any;
    declare formatter: any;
    declare obscure: boolean;
    declare autofocus: boolean;
    declare disabled: boolean;

    constructor(form?: any, name?: any, title: any = null, placeholder: any = null, helper: any = null, leading: any = null, size: any = 'large', kind: any = 'text', prefix: any = null, suffix: any = null, style: any = null, semanticLabel: any = null, props?: any) {
        super();
        if (form !== undefined) this.form = form;
        if (name !== undefined) this.name = name;
        if (title !== undefined) this.title = title;
        if (placeholder !== undefined) this.placeholder = placeholder;
        if (helper !== undefined) this.helper = helper;
        if (leading !== undefined) this.leading = leading;
        if (size !== undefined) this.size = size;
        if (kind !== undefined) this.kind = kind;
        if (prefix !== undefined) this.prefix = prefix;
        if (suffix !== undefined) this.suffix = suffix;
        if (style !== undefined) this.style = style;
        if (semanticLabel !== undefined) this.semanticLabel = semanticLabel;
        if (this.size === undefined) this.size = 'small';
        if (this.kind === undefined) this.kind = 'text';
        if (this.obscure === undefined) this.obscure = false;
        if (this.autofocus === undefined) this.autofocus = false;
        if (this.disabled === undefined) this.disabled = false;
        this.form = form;
        this.name = name;
        this.title = title;
        this.semanticLabel = semanticLabel;
        this.placeholder = placeholder;
        this.helper = helper;
        this.leading = leading;
        this.size = size;
        this.kind = kind;
        this.prefix = prefix;
        this.suffix = suffix;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let field = this.form.field(this.name);
        if (field == null) return new Box();
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; let $n5: any; let $n6: any; let $n7: any; let $n8: any; let $n9: any; let $n10: any; let $n11: any; let $n12: any; let $n13: any; let $n14: any; 
        return new TextInput(($n0 = field.value, $n1 = this.title, $n2 = this.placeholder, $n3 = this.helper, $n4 = VisualNode.fromString(field.visibleError), $n5 = this.leading, $n6 = this.size, $n7 = this.kind, $n8 = this.prefix, $n9 = this.suffix, $n10 = this.style, $n11 = this.semanticLabel, $n12 = this.obscure, $n13 = this.autofocus, $n14 = this.disabled || this.form.submitting, $n0), (value: string) => this.form.set(this.name, value), $n1, $n2, $n3, $n4, $n5, $n6, null, $n7, $n8, $n9, $n10, $n11, $n14, $n13, $n12, (focused: boolean) => {
            if (!focused) this.form.touch(this.name);
        }, { formatter: this.formatter });
    }
}

