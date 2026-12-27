import { BuildContext, ComponentContext } from "@equantic/runtime";
import { twinJson as $eq$json } from "../../utils/twin-json";

export class EmittedContexts {
    constructor() {
        this._context = null;
    }

    _context!: BuildContext | null;

    for(theme: any) {
        return this._context ?? (this._context = new ComponentContext(theme));
    }

    toJSON() {
        return $eq$json(this, []);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedContexts';
    }
}

