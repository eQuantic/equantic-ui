import { GestureRecognizer } from "./GestureRecognizer";

export class GestureDeadline {
    constructor(recognizer: GestureRecognizer, pointer: number, milliseconds: number) {
        this.recognizer = recognizer;
        this.pointer = pointer;
        this.milliseconds = milliseconds;
    }

    recognizer: GestureRecognizer = null!;
    pointer: number = 0;
    milliseconds: number = 0;
    dueMs: number | null = null;

    toString(): string {
        return 'eQuantic.UI.Primitives.GestureDeadline';
    }
}

