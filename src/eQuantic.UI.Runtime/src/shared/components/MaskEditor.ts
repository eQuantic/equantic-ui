import { $eq, $MaskResultHintValue } from "../runtime-exports";
import { MaskEngine } from "./MaskEngine";

export class MaskEditor {
    constructor(engine: MaskEngine = null!) {
        this.engine = engine;
        this.selectionStart = 0;
        this.selectionLength = 0;
        this._caretTestPos = 0;
    }

    engine!: MaskEngine;
    selectionStart!: number;
    selectionLength!: number;
    _caretTestPos!: number;

    get textOutput(): string {
        return String($eq.receiver(this.engine));
    }

    placeChar(target: MaskEngine, ch: string, startPosition: number, length: number, overwrite: boolean, hint: { v: $MaskResultHintValue }) {
        this._caretTestPos = startPosition;
        if (startPosition < this.engine.length) {
            if (length > 0) return target.replaceRange(ch, startPosition, (startPosition + length | 0) - 1 | 0, (($r0) => ({ get v() { return $r0._caretTestPos; }, set v($v) { $r0._caretTestPos = $v; } }))(this), (hint.v = hint.v! as $MaskResultHintValue, hint));
            return overwrite ? target.replace(ch, startPosition, (($r0) => ({ get v() { return $r0._caretTestPos; }, set v($v) { $r0._caretTestPos = $v; } }))(this), (hint.v = hint.v! as $MaskResultHintValue, hint)) : target.insertAt(String(ch), startPosition, (($r0) => ({ get v() { return $r0._caretTestPos; }, set v($v) { $r0._caretTestPos = $v; } }))(this), (hint.v = hint.v! as $MaskResultHintValue, hint));
        }
        hint.v = 'unavailableEditPosition';
        return false;
    }

    type(input: string, overwrite: boolean, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null = null) {
        let selectionLength = this.selectionLength;
        let hint!: $MaskResultHintValue; 
        if (this.placeChar(this.engine, input, this.selectionStart, selectionLength, overwrite, { get v() { return hint; }, set v($v) { hint = $v; } })) this.selectionStart = this._caretTestPos = this._caretTestPos + 1 | 0; else rejected?.(hint);
        if (selectionLength > 0) this.selectionLength = 0;
    }

    delete(forward: boolean, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null = null) {
        return this.deleteRange(forward, this.selectionStart, this.selectionLength, rejected);
    }

    deleteRange(forward: boolean, startPosition: number, selectionLength: number, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null) {
        this._caretTestPos = startPosition;
        if (selectionLength === 0) {
            if (!forward) {
                if (startPosition === 0) return;
                startPosition = startPosition - 1 | 0;
            } else if (startPosition === this.engine.length) {
                return;
            }
        }
        let endPosition = selectionLength > 0 ? (startPosition + selectionLength | 0) - 1 | 0 : startPosition;
        let oldText = this.textOutput;
        let hint!: $MaskResultHintValue; 
        if (this.engine.removeAt(startPosition, endPosition, { v: undefined! as any }, { get v() { return hint; }, set v($v) { hint = $v; } })) {
            if (this.textOutput !== oldText || selectionLength > 0) {
                this._caretTestPos = startPosition;
            } else if (hint === 'noEffect') {
                if (forward) {
                    this._caretTestPos = this.engine.findEditPositionFrom(startPosition, true);
                } else {
                    this._caretTestPos = this.engine.findAssignedEditPositionFrom(startPosition, true) === -1 ? this.engine.findAssignedEditPositionFrom(startPosition, false) : this.engine.findEditPositionFrom(startPosition, false);
                    if (this._caretTestPos !== -1) this._caretTestPos = this._caretTestPos + 1 | 0;
                }
                if (this._caretTestPos === -1) this._caretTestPos = startPosition;
            } else if (!forward) {
                this._caretTestPos = startPosition;
            }
        } else {
            rejected?.(hint);
        }
        this.selectionStart = this._caretTestPos;
        this.selectionLength = 0;
    }

    paste(text: string, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null = null) {
        if (!text) this.deleteRange(true, this.selectionStart, this.selectionLength, rejected); else this.replace(text, this.selectionStart, this.selectionLength, rejected);
    }

    setText(text: string, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null = null) {
        if (!text) this.deleteRange(true, 0, this.engine.length, rejected); else this.replace(text, 0, this.engine.length, rejected);
    }

    replace(text: string, startPosition: number, selectionLength: number, rejected: ((maskResultHint: $MaskResultHintValue) => void) | null) {
        let clone = this.engine.clone();
        let currentCaretPos = this._caretTestPos;
        let endPosition = (startPosition + selectionLength | 0) - 1 | 0;
        for (const ch of text.split('')) {
            if (!this.engine.verifyEscapeChar(ch, startPosition)) {
                let testPos = clone.findEditPositionFrom(startPosition, true);
                if (testPos === -1) {
                    rejected?.('unavailableEditPosition');
                    continue;
                }
                startPosition = testPos;
            }
            let length = endPosition >= startPosition ? 1 : 0;
            let hint!: $MaskResultHintValue; 
            if (this.placeChar(clone, ch, startPosition, length, length > 0, { get v() { return hint; }, set v($v) { hint = $v; } })) startPosition = this._caretTestPos + 1 | 0; else rejected?.(hint);
        }
        let removeHint!: $MaskResultHintValue; 
        if (selectionLength > 0 && startPosition <= endPosition && !clone.removeAt(startPosition, endPosition, (($r0) => ({ get v() { return $r0._caretTestPos; }, set v($v) { $r0._caretTestPos = $v; } }))(this), { get v() { return removeHint; }, set v($v) { removeHint = $v; } })) rejected?.(removeHint);
        let updateText = this.textOutput !== String($eq.receiver(clone));
        this.engine = clone;
        if (updateText) {
            this._caretTestPos = startPosition;
            this.selectionStart = this._caretTestPos;
            this.selectionLength = 0;
        } else {
            this._caretTestPos = currentCaretPos;
        }
    }

    toString(): string {
        return 'eQuantic.UI.Masking.MaskEditor';
    }
}

