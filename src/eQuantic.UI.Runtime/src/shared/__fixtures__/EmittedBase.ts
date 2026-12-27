import { twinJson as $eq$json } from "../../utils/twin-json";

export class EmittedBase {
    constructor(name: string = null!) {
        this.name = name;
    }

    name!: string;

    toJSON() {
        return $eq$json(this, ['name']);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.EmittedBase';
    }
}

