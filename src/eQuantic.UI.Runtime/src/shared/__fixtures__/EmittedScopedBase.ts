export abstract class EmittedScopedBase {
    constructor(count: number) {
        this.count = count;
    }

    count: number = 0;

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedScopedBase';
    }
}

