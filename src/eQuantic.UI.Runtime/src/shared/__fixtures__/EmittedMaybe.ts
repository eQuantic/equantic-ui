import { twinJson as $eq$json } from "../../utils/twin-json";
import { EmittedShapeBase } from "./EmittedShapeBase";

export class EmittedMaybe<T extends EmittedShapeBase> {
    constructor(shape: T) {
        this._shape = null!;
        this._shape = shape;
    }

    _shape!: T;

    area() {
        return this._shape?.area ?? 0;
    }

    toJSON() {
        return $eq$json(this, []);
    }
}

