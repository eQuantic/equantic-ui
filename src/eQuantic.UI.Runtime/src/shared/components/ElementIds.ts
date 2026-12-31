export class ElementIds {
    constructor() {}

    _last: number = 0;

    next() {
        return this._last = this._last + 1 | 0;
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.ElementIds';
    }
}

