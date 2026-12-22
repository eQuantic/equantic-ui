import { GestureRecognizer } from "./GestureRecognizer";

export abstract class GestureRecognizerFactory {
    constructor() {}

    abstract create(): GestureRecognizer;
    abstract initialize(recognizer: GestureRecognizer): void;

    toString(): string {
        return 'eQuantic.UI.Primitives.GestureRecognizerFactory';
    }
}

