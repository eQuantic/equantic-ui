import { boundDelegate as $eq$delegates$bound } from "../../utils/delegates";
import { listAdd as $eq$collections$listAdd, listForEach as $eq$collections$listForEach, listWalk as $eq$collections$listWalk, sequenceWalk as $eq$collections$sequenceWalk } from "../../utils/list-version";
import { twinJson as $eq$json } from "../../utils/twin-json";

export class EmittedWalk {
    constructor(depth: number) {
        this._children = [];
        this._heard = 0;
        this.depth = 0;
        this.depth = depth;
    }

    _children!: EmittedWalk[];
    _heard!: number;
    depth!: number;

    get heard(): number {
        return this._heard;
    }

    add(child: EmittedWalk) {
        return $eq$collections$listAdd(this._children, child);
    }

    landing(target: number): number {
        if (this.depth === target) return this.depth;
        for (const child of $eq$collections$listWalk(this._children)) {
            let inChild = child.landing(target);
            if (inChild >= 0) return inChild;
        }
        return -1;
    }

    deepest(): EmittedWalk {
        let deepest: EmittedWalk = this;
        for (const child of $eq$collections$listWalk(this._children)) {
            let under = child.deepest();
            if (under.depth > deepest.depth) deepest = under;
        }
        return deepest;
    }

    find(depth: number): EmittedWalk | null {
        if (this.depth === depth) return this;
        for (const child of $eq$collections$listWalk(this._children)) { let found: any; if ((found = child.find(depth)) != null) return found; }
        return null;
    }

    mark(depth: number) {
        if (depth > 0) this.mark(depth - 1 | 0);
    }

    visit(walk: EmittedWalk): void {
        return $eq$collections$listForEach(walk._children, $eq$delegates$bound(this, this.visit));
    }

    async countAsync(n: number): Promise<number> {
        if (n <= 0) return 0;
        await new Promise(($resolve) => setTimeout($resolve, 0));
        return 1 + await this.countAsync(n - 1 | 0) | 0;
    }

    static isEven(n: number): boolean {
        return n === 0 || EmittedWalk.isOdd(n - 1 | 0);
    }

    static isOdd(n: number): boolean {
        return n !== 0 && EmittedWalk.isEven(n - 1 | 0);
    }

    sum(n: number) {
        const add = (k: number): number => {
            return k <= 0 ? 0 : k + add(k - 1 | 0) | 0;
        };
        return add(n);
    }

    hear() {
        return (_hasFocus: boolean) => this._heard = this._heard + 1 | 0;
    }

    hearBoth() {
        return (_count: number, _label: string) => {
            this._heard = this._heard + 1 | 0;
        };
    }

    hearDelegate() {
        return (_hasFocus: boolean) => {
            this._heard = this._heard + 1 | 0;
        };
    }

    count(values: number[]) {
        const step = (total: number, _value: number) => {
            return total + 1 | 0;
        };
        let total = 0;
        for (const value of $eq$collections$sequenceWalk(values)) total = step(total, value);
        return total;
    }

    toJSON() {
        return $eq$json(this, ['depth', 'heard']);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedWalk';
    }
}

