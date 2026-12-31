import { FieldError } from "./FieldError";
import { FieldRule } from "./FieldRule";
import { FormField } from "./FormField";
import { count as $eq$collections$count } from "../../utils/collections";
import { filter as $eq$exceptions$filter, is as $eq$exceptions$is } from "../../utils/exceptions";
import { listAdd as $eq$collections$listAdd, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { join as $eq$text$join } from "../../utils/string-statics";

export class FormController {
    constructor() {
        this._fields = [];
        this.changed = null;
        this.submitting = false;
        this.submitError = null;
    }

    _fields!: FormField[];
    changed!: (() => void) | null;
    submitting!: boolean;
    submitError!: string | null;

    get fields(): FormField[] {
        return this._fields;
    }

    get valid(): boolean {
        for (const entry of $eq$collections$listWalk(this._fields)) if (entry.relevant && !(entry.error == null)) return false;
        return true;
    }

    get dirty(): boolean {
        for (const entry of $eq$collections$listWalk(this._fields)) if (entry.dirty) return true;
        return false;
    }

    add(name: string, initial: string = '', rules: FieldRule[] | null = null, relevantWhen: (() => boolean) | null = null) {
        let field = new FormField(name, initial, rules, relevantWhen);
        $eq$collections$listAdd(this._fields, field);
        return field;
    }

    field(name: string) {
        for (const field of $eq$collections$listWalk(this._fields)) if (field.name === name) return field;
        return null;
    }

    set(name: string, value: string) {
        let target = this.field(name);
        if (target == null) return;
        target.set(value);
        for (const entry of $eq$collections$listWalk(this._fields)) if (!(entry === target)) entry.revalidateNow();
        this.changed?.();
    }

    revalidate() {
        for (const field of $eq$collections$listWalk(this._fields)) field.revalidateNow();
        this.changed?.();
    }

    touch(name: string) {
        this.field(name)?.touch();
        this.changed?.();
    }

    validate() {
        for (const field of $eq$collections$listWalk(this._fields)) field.reveal();
        this.changed?.();
        return this.valid;
    }

    reset() {
        for (const field of $eq$collections$listWalk(this._fields)) field.reset();
        this.submitError = null;
        this.changed?.();
    }

    accept() {
        for (const field of $eq$collections$listWalk(this._fields)) field.accept();
        this.submitError = null;
        this.changed?.();
    }

    async submitAsync(submit: () => void) {
        if (this.submitting) return false;
        if (!this.validate()) return false;
        this.submitting = true;
        this.submitError = null;
        this.changed?.();
        try {
            await submit();
            return true;
        } catch ($e: any) {
            let refusal = $e;
            let cancelled = $e;
            let error = $e;
            if ($eq$exceptions$is($e, 'eQuantic.UI.Primitives.ServerValidationException')) {
                this.applyServerErrors(refusal.errors, $eq$collections$count(refusal.errors) === 0 ? refusal.message : null);
                return false;
            } else if ($eq$exceptions$is($e, 'System.OperationCanceledException') && $eq$exceptions$filter(() => !($eq$exceptions$is(cancelled.innerException, 'System.TimeoutException')))) {
                return false;
            } else {
                this.submitError = error.message;
                return false;
            }
        } finally {
            this.submitting = false;
            this.changed?.();
        }
    }

    applyServerErrors(errors: FieldError[], formError: string | null = null) {
        let unclaimed: string[] = [];
        if (!(formError == null)) $eq$collections$listAdd(unclaimed, formError);
        for (const error of $eq$collections$sequenceWalk(errors)) {
            let named: any; 
            if ((($0) => (($0 != null && $0.relevant === true) && (named = $0, true)))(this.field(error.field))) named.fail(error.message); else $eq$collections$listAdd(unclaimed, error.message);
        }
        this.submitError = unclaimed.length === 0 ? null : $eq$text$join(' ', unclaimed);
        this.changed?.();
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.FormController';
    }
}

