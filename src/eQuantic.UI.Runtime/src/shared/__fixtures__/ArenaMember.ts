import { listAdd as $eq$collections$listAdd } from "../../utils/list-version";
import { plain as $eq$text$plain } from "../../utils/plain-text";
import { twinJson as $eq$json } from "../../utils/twin-json";

export class ArenaMember {
    static $interfaces = ['eQuantic.UI.Primitives.IGestureArenaMember'];

    constructor(name: string, heard: string[]) {
        this._name = null!;
        this._heard = null!;
        this._name = name;
        this._heard = heard;
    }

    _name!: string;
    _heard!: string[];

    acceptGesture(pointer: number) {
        return $eq$collections$listAdd(this._heard, `${this._name}.accept ${$eq$text$plain(pointer, 'int32')}`);
    }

    rejectGesture(pointer: number) {
        return $eq$collections$listAdd(this._heard, `${this._name}.reject ${$eq$text$plain(pointer, 'int32')}`);
    }

    toJSON() {
        return $eq$json(this, []);
    }

    toString(): string {
        return 'eQuantic.UI.Web.Tests.Fixtures.ArenaMember';
    }
}

