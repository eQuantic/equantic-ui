import { $GestureArenaPhaseValue } from "../runtime-exports";

export class GestureArenaPointer {
    constructor(pointer: number) {
        this.members = [];
        this.phase = 'open';
        this.pointer = pointer;
    }

    pointer: number = 0;
    members!: any[];
    phase!: $GestureArenaPhaseValue;
    eagerWinner: any = null;

    toString(): string {
        return 'eQuantic.UI.Primitives.GestureArenaPointer';
    }
}

