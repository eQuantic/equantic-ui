import { EmittedShape } from "./EmittedShape";

export abstract class EmittedFramed extends EmittedShape {
    constructor() {
        super();
    }

    child: EmittedShape | null = null;

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedFramed';
    }
}

