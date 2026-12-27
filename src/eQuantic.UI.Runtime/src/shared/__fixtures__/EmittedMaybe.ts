import { $eq } from "@equantic/runtime";
import { EmittedShapeBase } from "./EmittedShapeBase";

export class EmittedMaybe<T extends EmittedShapeBase> {
    constructor(shape: T) {
        this._shape = shape;
    }

    _shape: T = null!;

    area() {
        return this._shape?.area ?? 0;
    }

    toJSON() {
        return $eq.json(this, []);
    }
}

