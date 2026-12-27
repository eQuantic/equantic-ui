import { $eq } from "@equantic/runtime";

export class EmittedStores {
    constructor() {
        this.$text = '';
        this.$lazy = null;
        this.$checked = null;
        this.$trimmed = '';
        this.$maybe = null;
        this.$count = 0;
        this.$made = () => 1;
    }

    $text!: string | null;
    $lazy!: string | null;
    $checked!: string | null;
    $trimmed!: string;
    $maybe!: string | null;
    $count!: number;
    $made!: (() => number) | null;

    get text(): string {
        return this.$text ?? '';
    }

    set text(value: string) {
        this.$text = value.length === 0 ? null : value;
    }

    get lazy(): string {
        return this.$lazy ?? (this.$lazy = 'lazy');
    }

    set lazy(value: string) {
        this.$lazy = value;
    }

    get checked(): string {
        if (this.$checked == null) return 'none';
        return this.$checked;
    }

    set checked(value: string) {
        this.$checked = value;
    }

    get trimmed(): string {
        return this.$trimmed;
    }

    set trimmed(value: string) {
        this.$trimmed = $eq.text.trim(value);
    }

    get maybe(): string | null {
        return this.$maybe;
    }

    set maybe(value: string | null) {
        this.$maybe = (value == null ? null : $eq.text.trim(value));
    }

    get count(): number {
        return this.$count;
    }

    set count(value: number) {
        this.$count = value + 1 | 0;
    }

    get made(): () => number {
        return this.$made ?? (() => 0);
    }

    set made(value: () => number) {
        this.$made = value() === 0 ? null : value;
    }

    static $shared: string | null = 'shared';

    static get shared(): string {
        return this.$shared ?? 'none';
    }

    static set shared(value: string) {
        this.$shared = value.length === 0 ? null : value;
    }

    static $kept: string = 'kept';

    static get kept(): string {
        return this.$kept;
    }

    static set kept(value: string) {
        this.$kept = $eq.text.trim(value);
    }

    toJSON() {
        return $eq.json(this);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedStores';
    }
}

