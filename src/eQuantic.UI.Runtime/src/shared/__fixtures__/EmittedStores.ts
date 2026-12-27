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
        this.$named = () => null;
        this.$loose = '';
        this.$missing = null;
        this.$proved = '';
        this.$long = '';
        this.$later = '';
    }

    $text!: string | null;
    $lazy!: string | null;
    $checked!: string | null;
    $trimmed!: string;
    $maybe!: string | null;
    $count!: number;
    $made!: (() => number) | null;
    $named!: (() => string | null) | null;
    $loose!: string | null;
    $missing!: string | null;
    $proved!: string | null;
    $long!: string | null;
    $later!: string | null;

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
        return this.$checked!;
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

    get named(): () => string | null {
        return this.$named ?? (() => null);
    }

    set named(value: () => string | null) {
        this.$named = value() === '' ? null : value;
    }

    set loose(value: string) {
        this.$loose = value;
    }

    get loose(): string {
        return this.$loose!;
    }

    get missing(): string {
        return this.$missing!;
    }

    set missing(value: string) {
        this.$missing = value;
    }

    get proved(): string {
        $eq.guard.throwIfNull(this.$proved, 'field');
        return this.$proved!;
    }

    set proved(value: string) {
        this.$proved = value;
    }

    get long(): string {
        return $eq.nullable.cmp((this.$long?.length ?? null), 3, ($a, $b) => $a > $b) ? this.$long! : '';
    }

    set long(value: string) {
        this.$long = value;
    }

    get later(): string {
        if (this.$later == null) return '';
        let length = () => this.$later!.length;
        return $eq.text.format(length(), null, undefined, undefined, 'int32');
    }

    set later(value: string) {
        this.$later = value;
    }

    get told(): number {
        return ((this.loose.length + this.missing.length | 0) + this.proved.length | 0) + this.long.length | 0;
    }

    static $open: string | null = '';

    static get open(): string {
        return this.$open!;
    }

    static set open(value: string) {
        this.$open = value;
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

