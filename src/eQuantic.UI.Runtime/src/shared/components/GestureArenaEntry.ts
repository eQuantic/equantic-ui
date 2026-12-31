import { $GestureDispositionValue } from "../runtime-exports";
import { GestureArena } from "./GestureArena";
import { GestureArenaPointer } from "./GestureArenaPointer";

export class GestureArenaEntry {
    constructor(arena: GestureArena, pointer: GestureArenaPointer, member: any) {
        this._arena = arena;
        this._pointer = pointer;
        this._member = member;
    }

    _arena: GestureArena = null!;
    _pointer: GestureArenaPointer = null!;
    _member: any = null;

    get pointer(): number {
        return this._pointer.pointer;
    }

    resolve(disposition: $GestureDispositionValue) {
        return this._arena.resolve(this._pointer, this._member, disposition);
    }

    toString(): string {
        return 'eQuantic.UI.Primitives.GestureArenaEntry';
    }
}

