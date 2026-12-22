import { $SizeVariantValue, $VariantValue, BuildContext, StatelessComponent, VisualNode } from "../runtime-exports";
import { Button } from "./Button";
import { FormController } from "./FormController";

export class FormSubmit extends StatelessComponent {
    static $typeId = 'eQuantic.UI.Components.FormSubmit';
    declare form: FormController;
    declare child: VisualNode;
    declare onSubmit: () => void;
    declare variant: $VariantValue;
    declare size: $SizeVariantValue;
    declare wide: boolean;
    declare style: any;

    constructor(form?: any, child?: any, onSubmit?: any, variant: any = 'primary', size: any = 'medium', style: any = null, props?: any) {
        super();
        if (form !== undefined) this.form = form;
        if (child !== undefined) this.child = child;
        if (onSubmit !== undefined) this.onSubmit = onSubmit;
        if (variant !== undefined) this.variant = variant;
        if (size !== undefined) this.size = size;
        if (style !== undefined) this.style = style;
        if (this.variant === undefined) this.variant = 'primary';
        if (this.size === undefined) this.size = 'small';
        if (this.wide === undefined) this.wide = false;
        this.form = form;
        this.child = child;
        this.onSubmit = onSubmit;
        this.variant = variant;
        this.size = size;
        this.style = style;
        if (props && typeof props === 'object') Object.assign(this, props);
    }

    build(_context: BuildContext) {
        let $n0: any; let $n1: any; let $n2: any; let $n3: any; let $n4: any; let $n5: any; 
        return new Button(($n0 = this.child, $n1 = this.variant, $n2 = this.size, $n3 = this.style, $n4 = this.form.submitting, $n5 = this.wide, $n0), $n1, $n2, null, $n3, null, false, $n5, false, $n4, { onPressed: () => this.form.submitAsync(this.onSubmit) });
    }
}

