import { GestureRecognizer } from "./GestureRecognizer";
import { GestureRecognizerFactory } from "./GestureRecognizerFactory";

export class GestureRecognizerFactoryWithHandlers<T extends GestureRecognizer> extends GestureRecognizerFactory {
    constructor(create: () => T, initialize: (t: T) => void) {
        super();
        this._create = create;
        this._initialize = initialize;
    }

    _create: () => T = null!;
    _initialize: (t: T) => void = null!;

    create() {
        return this._create();
    }

    initialize(recognizer: GestureRecognizer) {
        return this._initialize((recognizer as T));
    }
}

