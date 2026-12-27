import { twinJson as $eq$json } from "../../utils/twin-json";
import { EmittedBase } from "./EmittedBase";

export class EmittedBag extends EmittedBase {
    constructor(name: string) {
        const $$_items: (string | null)[] = [];
        super(name);
        this._items = $$_items;
    }

    _items!: (string | null)[];

    get count(): number {
        return this._items.length;
    }

    toJSON() {
        return $eq$json(this, ['count', 'name']);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedBag';
    }
}

