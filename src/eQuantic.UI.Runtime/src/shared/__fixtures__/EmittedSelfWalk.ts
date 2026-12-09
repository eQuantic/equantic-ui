export class EmittedSelfWalk {
    constructor() {
        this.next = null;
        this.weight = 0;
    }

    next!: EmittedSelfWalk | null;
    weight!: number;

    count() {
        let n: EmittedSelfWalk | null = this;
        let c = 0;
        while (n != null) {
            c = c + 1 | 0;
            n = n.next;
        }
        return c;
    }

    heaviest(other: EmittedSelfWalk) {
        let best: EmittedSelfWalk = this;
        if (other.weight > best.weight) best = other;
        return best;
    }

    weigh() {
        let self: EmittedSelfWalk = this;
        return () => self.weight;
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedSelfWalk';
    }
}

