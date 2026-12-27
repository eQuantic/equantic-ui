export class EmittedChain {
    constructor() {}

    parent: EmittedChain | null = null;

    depth() {
        let depth = 0;
        for (let at: EmittedChain | null = this; at != null; at = at.parent) depth = depth + 1 | 0;
        return depth;
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedChain';
    }
}

