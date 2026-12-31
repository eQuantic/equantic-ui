import { $eq, BuildContext, ComponentContext } from "@equantic/runtime";

export class EmittedContexts {
    constructor() {}

    _context: BuildContext | null = null;

    for(theme: any) {
        return this._context ?? (this._context = new ComponentContext(theme));
    }

    toJSON() {
        return $eq.json(this, []);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedContexts';
    }
}

