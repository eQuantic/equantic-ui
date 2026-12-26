import { $eq, $MaskCaseConversionValue, $MaskResultHintValue } from "../runtime-exports";
import { MaskCharDescriptor } from "./MaskCharDescriptor";

export class MaskEngine {
    constructor(mask: string, allowPromptAsInput: boolean = true, promptChar: string = '_', passwordChar: string = '\u0000', asciiOnly: boolean = false) {
        this._text = null!;
        this._descriptors = null!;
        this._requiredEditChars = 0;
        this._optionalEditChars = 0;
        this._requiredCharCount = 0;
        this.mask = null!;
        this.allowPromptAsInput = false;
        this.asciiOnly = false;
        this.promptChar = '\u0000';
        this.passwordChar = '\u0000';
        this.resetOnPrompt = true;
        this.resetOnSpace = true;
        this.skipLiterals = true;
        this.includePrompt = false;
        this.includeLiterals = true;
        this.assignedEditPositionCount = 0;
        $eq.guard.throwIfNullOrEmpty(mask, 'mask');
        for (const c of mask.split('')) {
            if (!MaskEngine.isPrintableChar(c)) throw $eq.exceptions.create(['System.ArgumentException', 'System.SystemException', 'System.Exception'], 'The specified mask contains invalid characters.');
        }
        this.mask = mask;
        this.allowPromptAsInput = allowPromptAsInput;
        this.promptChar = promptChar;
        this.passwordChar = passwordChar;
        this.asciiOnly = asciiOnly;
        let text = $eq.text.stringBuilder();
        this._descriptors = [];
        let caseConversion: $MaskCaseConversionValue = 'none';
        let escapedChar = false;
        let charType = 8;
        let symbol = '';
        for (let maskPos = 0; maskPos < mask.length; maskPos = maskPos + 1 | 0) {
            let ch = mask[maskPos];
            if (!escapedChar) {
                switch (ch) {
                    case '.':
                        symbol = $eq.text.numberFormat(false).numberDecimalSeparator;
                        charType = 4;
                        break;
                    case ',':
                        symbol = $eq.text.numberFormat(false).numberGroupSeparator;
                        charType = 4;
                        break;
                    case ':':
                        symbol = $eq.text.dateTimeFormat(false).timeSeparator;
                        charType = 4;
                        break;
                    case '/':
                        symbol = $eq.text.dateTimeFormat(false).dateSeparator;
                        charType = 4;
                        break;
                    case '$':
                        symbol = $eq.text.numberFormat(false).currencySymbol;
                        charType = 4;
                        break;
                    case '<':
                        caseConversion = 'toLower';
                        continue;
                    case '>':
                        caseConversion = 'toUpper';
                        continue;
                    case '|':
                        caseConversion = 'none';
                        continue;
                    case '\\':
                        escapedChar = true;
                        charType = 8;
                        continue;
                    case '0':
                    case 'L':
                    case '&':
                    case 'A':
                        this._requiredEditChars = this._requiredEditChars + 1 | 0;
                        ch = promptChar;
                        charType = 2;
                        break;
                    case '?':
                    case '9':
                    case '#':
                    case 'C':
                    case 'a':
                        this._optionalEditChars = this._optionalEditChars + 1 | 0;
                        ch = promptChar;
                        charType = 1;
                        break;
                    default:
                        charType = 8;
                        break;
                }
            } else {
                escapedChar = false;
            }
            let descriptor = new MaskCharDescriptor(maskPos, charType);
            if (descriptor.isEditPosition) descriptor.caseConversion = caseConversion;
            if (charType !== 4) symbol = String(ch);
            for (const written of symbol.split('')) {
                text.append(written);
                $eq.collections.listAdd(this._descriptors, descriptor);
            }
        }
        this._text = text.toString().split('');
    }

    _text!: string[];
    _descriptors!: MaskCharDescriptor[];
    _requiredEditChars!: number;
    _optionalEditChars!: number;
    _requiredCharCount!: number;
    mask!: string;
    allowPromptAsInput!: boolean;
    asciiOnly!: boolean;
    promptChar!: string;
    passwordChar!: string;
    resetOnPrompt!: boolean;
    resetOnSpace!: boolean;
    skipLiterals!: boolean;
    includePrompt!: boolean;
    includeLiterals!: boolean;
    assignedEditPositionCount!: number;
    static invalidIndex: number = -1;
    static space: string = ' ';

    get isPassword(): boolean {
        return this.passwordChar !== '\u0000';
    }

    get length(): number {
        return this._text.length;
    }

    get editPositionCount(): number {
        return this._optionalEditChars + this._requiredEditChars | 0;
    }

    get availableEditPositionCount(): number {
        return this.editPositionCount - this.assignedEditPositionCount | 0;
    }

    get lastAssignedPosition(): number {
        return this.findAssignedEditPositionFrom(this._text.length - 1 | 0, false);
    }

    get maskCompleted(): boolean {
        return this._requiredCharCount === this._requiredEditChars;
    }

    get maskFull(): boolean {
        return this.assignedEditPositionCount === this.editPositionCount;
    }

    clone() {
        let $n0: MaskEngine; 
        let clone = ($n0 = new MaskEngine(this.mask, this.allowPromptAsInput, this.promptChar, this.passwordChar, this.asciiOnly), $n0.resetOnPrompt = false, $n0.resetOnSpace = false, $n0.skipLiterals = false, $n0);
        for (let position = 0; position < this._text.length; position = position + 1 | 0) {
            let descriptor = this._descriptors[position];
            if (descriptor.isEditPosition && descriptor.isAssigned) ($o => ($o.$))(clone.replace(this._text[position], position));
        }
        clone.resetOnPrompt = this.resetOnPrompt;
        clone.resetOnSpace = this.resetOnSpace;
        clone.skipLiterals = this.skipLiterals;
        clone.includeLiterals = this.includeLiterals;
        clone.includePrompt = this.includePrompt;
        return clone;
    }

    add(input: string) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            let lastAssignedPos = this.lastAssignedPosition;
            if (lastAssignedPos === (this._text.length - 1 | 0)) {
                testPosition = this._text.length;
                resultHint = 'unavailableEditPosition';
                return false;
            }
            testPosition = this.findEditPositionFrom(lastAssignedPos + 1 | 0, true);
            if (testPosition === MaskEngine.invalidIndex) {
                resultHint = 'unavailableEditPosition';
                testPosition = this._text.length;
                return false;
            }
            return ($o => (resultHint = $o.resultHint, $o.$))(this.testSetChar(input, testPosition));
        })();
        return { $: $r, testPosition, resultHint };
    }

    addString(input: string) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            $eq.guard.throwIfNull(input, 'input');
            testPosition = this.lastAssignedPosition + 1 | 0;
            if (input.length === 0) {
                resultHint = 'noEffect';
                return true;
            }
            return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testSetString(input, testPosition));
        })();
        return { $: $r, testPosition, resultHint };
    }

    insertAt(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            $eq.guard.throwIfNull(input, 'input');
            if (position < 0 || position >= this._text.length) {
                testPosition = position;
                resultHint = 'positionOutOfRange';
                return false;
            }
            return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.insertAtInt(input, position));
        })();
        return { $: $r, testPosition, resultHint };
    }

    insertAtInt(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (input.length === 0) {
                testPosition = position;
                resultHint = 'noEffect';
                return true;
            }
            if (!($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testString(input, position))) return false;
            let srcPos = this.findEditPositionFrom(position, true);
            let shiftNeeded = this.findAssignedEditPositionInRange(srcPos, testPosition, true) !== MaskEngine.invalidIndex;
            let lastAssignedPos = this.lastAssignedPosition;
            if (shiftNeeded && testPosition === (this._text.length - 1 | 0)) {
                resultHint = 'unavailableEditPosition';
                testPosition = this._text.length;
                return false;
            }
            let dstPos = this.findEditPositionFrom(testPosition + 1 | 0, true);
            if (shiftNeeded) {
                let tempHint: $MaskResultHintValue = 'unknown';
                while (true) {
                    if (dstPos === MaskEngine.invalidIndex) {
                        resultHint = 'unavailableEditPosition';
                        testPosition = this._text.length;
                        return false;
                    }
                    if (this._descriptors[srcPos].isAssigned && !($o => (tempHint = $o.resultHint, $o.$))(this.testChar(this._text[srcPos], dstPos))) {
                        resultHint = tempHint;
                        testPosition = dstPos;
                        return false;
                    }
                    if (srcPos === lastAssignedPos) break;
                    srcPos = this.findEditPositionFrom(srcPos + 1 | 0, true);
                    dstPos = this.findEditPositionFrom(dstPos + 1 | 0, true);
                }
                if ((({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[tempHint] ?? tempHint) > (({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[resultHint] ?? resultHint)) resultHint = tempHint;
                while (srcPos >= position) {
                    if (this._descriptors[srcPos].isAssigned) this.setChar(this._text[srcPos], dstPos); else this.resetChar(dstPos);
                    dstPos = this.findEditPositionFrom(dstPos - 1 | 0, false);
                    srcPos = this.findEditPositionFrom(srcPos - 1 | 0, false);
                }
            }
            this.setString(input, position);
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    replace(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (position < 0 || position >= this._text.length) {
                testPosition = position;
                resultHint = 'positionOutOfRange';
                return false;
            }
            testPosition = position;
            if (!this.testEscapeChar(input, testPosition)) testPosition = this.findEditPositionFrom(testPosition, true);
            if (testPosition === MaskEngine.invalidIndex) {
                resultHint = 'unavailableEditPosition';
                testPosition = position;
                return false;
            }
            return ($o => (resultHint = $o.resultHint, $o.$))(this.testSetChar(input, testPosition));
        })();
        return { $: $r, testPosition, resultHint };
    }

    replaceRange(input: string, startPosition: number, endPosition: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (endPosition >= this._text.length) {
                testPosition = endPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (startPosition < 0 || startPosition > endPosition) {
                testPosition = startPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (startPosition === endPosition) {
                testPosition = startPosition;
                return ($o => (resultHint = $o.resultHint, $o.$))(this.testSetChar(input, startPosition));
            }
            return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.replaceStringRange(String(input), startPosition, endPosition));
        })();
        return { $: $r, testPosition, resultHint };
    }

    replaceString(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            $eq.guard.throwIfNull(input, 'input');
            if (position < 0 || position >= this._text.length) {
                testPosition = position;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (input.length === 0) return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.removeAt(position, position));
            return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testSetString(input, position));
        })();
        return { $: $r, testPosition, resultHint };
    }

    replaceStringRange(input: string, startPosition: number, endPosition: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            $eq.guard.throwIfNull(input, 'input');
            if (endPosition >= this._text.length) {
                testPosition = endPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (startPosition < 0 || startPosition > endPosition) {
                testPosition = startPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (input.length === 0) return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.removeAt(startPosition, endPosition));
            if (!($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testString(input, startPosition))) return false;
            if (this.assignedEditPositionCount > 0) {
                if (testPosition < endPosition) {
                    let removedAt: any; let removeHint!: $MaskResultHintValue; 
                    if (!($o => (removedAt = $o.testPosition, removeHint = $o.resultHint, $o.$))(this.removeAtInt(testPosition + 1 | 0, endPosition))) {
                        testPosition = removedAt;
                        resultHint = removeHint;
                        return false;
                    }
                    if (removeHint === 'success' && resultHint !== removeHint) resultHint = 'sideEffect';
                } else if (testPosition > endPosition) {
                    let lastAssignedPos = this.lastAssignedPosition;
                    let dstPos = testPosition + 1 | 0;
                    let srcPos = endPosition + 1 | 0;
                    while (true) {
                        srcPos = this.findEditPositionFrom(srcPos, true);
                        dstPos = this.findEditPositionFrom(dstPos, true);
                        if (dstPos === MaskEngine.invalidIndex) {
                            testPosition = this._text.length;
                            resultHint = 'unavailableEditPosition';
                            return false;
                        }
                        let shiftHint!: $MaskResultHintValue; 
                        if (!($o => (shiftHint = $o.resultHint, $o.$))(this.testChar(this._text[srcPos], dstPos))) {
                            testPosition = dstPos;
                            resultHint = shiftHint;
                            return false;
                        }
                        if (shiftHint === 'success' && resultHint !== shiftHint) resultHint = 'success';
                        if (srcPos === lastAssignedPos) break;
                        srcPos = srcPos + 1 | 0;
                        dstPos = dstPos + 1 | 0;
                    }
                    while (dstPos > testPosition) {
                        this.setChar(this._text[srcPos], dstPos);
                        srcPos = this.findEditPositionFrom(srcPos - 1 | 0, false);
                        dstPos = this.findEditPositionFrom(dstPos - 1 | 0, false);
                    }
                }
            }
            this.setString(input, startPosition);
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    remove() {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            let lastAssignedPos = this.lastAssignedPosition;
            if (lastAssignedPos === MaskEngine.invalidIndex) {
                testPosition = 0;
                resultHint = 'noEffect';
                return true;
            }
            this.resetChar(lastAssignedPos);
            testPosition = lastAssignedPos;
            resultHint = 'success';
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    removeAt(startPosition: number, endPosition: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (endPosition >= this._text.length) {
                testPosition = endPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            if (startPosition < 0 || startPosition > endPosition) {
                testPosition = startPosition;
                resultHint = 'positionOutOfRange';
                return false;
            }
            return ($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.removeAtInt(startPosition, endPosition));
        })();
        return { $: $r, testPosition, resultHint };
    }

    removeAtInt(startPosition: number, endPosition: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            let lastAssignedPos = this.lastAssignedPosition;
            let dstPos = this.findEditPositionInRange(startPosition, endPosition, true);
            resultHint = 'noEffect';
            testPosition = startPosition;
            if (dstPos === MaskEngine.invalidIndex || dstPos > lastAssignedPos) return true;
            let shiftNeeded = endPosition < lastAssignedPos;
            if (this.findAssignedEditPositionInRange(startPosition, endPosition, true) !== MaskEngine.invalidIndex) resultHint = 'success';
            if (shiftNeeded) {
                let srcPos = this.findEditPositionFrom(endPosition + 1 | 0, true);
                let shiftStart = srcPos;
                startPosition = dstPos;
                while (true) {
                    let srcCh = this._text[srcPos];
                    let testHint!: $MaskResultHintValue; 
                    if ((srcCh !== this.promptChar || this._descriptors[srcPos].isAssigned) && !($o => (testHint = $o.resultHint, $o.$))(this.testChar(srcCh, dstPos))) {
                        resultHint = testHint;
                        testPosition = dstPos;
                        return false;
                    }
                    if (srcPos === lastAssignedPos) break;
                    srcPos = this.findEditPositionFrom(srcPos + 1 | 0, true);
                    dstPos = this.findEditPositionFrom(dstPos + 1 | 0, true);
                }
                if ((($0) => (({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[$0] ?? $0))('sideEffect') > (({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[resultHint] ?? resultHint)) resultHint = 'sideEffect';
                srcPos = shiftStart;
                dstPos = startPosition;
                while (true) {
                    let srcCh = this._text[srcPos];
                    if (srcCh === this.promptChar && !this._descriptors[srcPos].isAssigned) {
                        this.resetChar(dstPos);
                    } else {
                        this.setChar(srcCh, dstPos);
                        this.resetChar(srcPos);
                    }
                    if (srcPos === lastAssignedPos) break;
                    srcPos = this.findEditPositionFrom(srcPos + 1 | 0, true);
                    dstPos = this.findEditPositionFrom(dstPos + 1 | 0, true);
                }
                startPosition = dstPos + 1 | 0;
            }
            if (startPosition <= endPosition) this.resetString(startPosition, endPosition);
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    set(input: string) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            $eq.guard.throwIfNull(input, 'input');
            testPosition = 0;
            if (input.length === 0) {
                ($o => (resultHint = $o.resultHint, $o.$))(this.clear());
                return true;
            }
            if (!($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testSetString(input, testPosition))) return false;
            let resetPos = this.findAssignedEditPositionFrom(testPosition + 1 | 0, true);
            if (resetPos !== MaskEngine.invalidIndex) this.resetString(resetPos, this._text.length - 1 | 0);
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    clear() {
        let resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (this.assignedEditPositionCount === 0) {
                resultHint = 'noEffect';
                return;
            }
            resultHint = 'success';
            for (let position = 0; position < this._text.length; position = position + 1 | 0) this.resetChar(position);
        })();
        return { $: $r, resultHint };
    }

    isEditPosition(position: number) {
        return position >= 0 && position < this._text.length && this._descriptors[position].isEditPosition;
    }

    isAvailablePosition(position: number) {
        return position >= 0 && position < this._text.length && this._descriptors[position].isEditPosition && !this._descriptors[position].isAssigned;
    }

    isLiteralPosition(position: number) {
        return position >= 0 && position < this._text.length && this._descriptors[position].isLiteralPosition;
    }

    findEditPositionFrom(position: number, direction: boolean) {
        return direction ? this.findEditPositionInRange(position, this._text.length - 1 | 0, true) : this.findEditPositionInRange(0, position, false);
    }

    findEditPositionInRange(startPosition: number, endPosition: number, direction: boolean) {
        return this.findPositionInRange(startPosition, endPosition, direction, 1 | 2);
    }

    findNonEditPositionInRange(startPosition: number, endPosition: number, direction: boolean) {
        return this.findPositionInRange(startPosition, endPosition, direction, 8 | 4);
    }

    findAssignedEditPositionFrom(position: number, direction: boolean) {
        if (this.assignedEditPositionCount === 0) return MaskEngine.invalidIndex;
        return direction ? this.findAssignedEditPositionInRange(position, this._text.length - 1 | 0, true) : this.findAssignedEditPositionInRange(0, position, false);
    }

    findAssignedEditPositionInRange(startPosition: number, endPosition: number, direction: boolean) {
        return this.assignedEditPositionCount === 0 ? MaskEngine.invalidIndex : this.findEditPositionAssignedOrNot(startPosition, endPosition, direction, true);
    }

    findUnassignedEditPositionFrom(position: number, direction: boolean) {
        return direction ? this.findEditPositionAssignedOrNot(position, this._text.length - 1 | 0, true, false) : this.findEditPositionAssignedOrNot(0, position, false, false);
    }

    findEditPositionAssignedOrNot(startPosition: number, endPosition: number, direction: boolean, assigned: boolean) {
        do {
            let testPosition = this.findEditPositionInRange(startPosition, endPosition, direction);
            if (testPosition === MaskEngine.invalidIndex) break;
            if (this._descriptors[testPosition].isAssigned === assigned) return testPosition;
            if (direction) startPosition = startPosition + 1 | 0; else endPosition = endPosition - 1 | 0;
        } while (startPosition <= endPosition);
        return MaskEngine.invalidIndex;
    }

    findPositionInRange(startPosition: number, endPosition: number, direction: boolean, charTypeFlags: number) {
        if (startPosition < 0) startPosition = 0;
        if (endPosition >= this._text.length) endPosition = this._text.length - 1 | 0;
        if (startPosition > endPosition) return MaskEngine.invalidIndex;
        while (startPosition <= endPosition) {
            let testPosition = direction ? (($old) => (startPosition = $old + 1 | 0, $old))(startPosition) : (($old) => (endPosition = $old - 1 | 0, $old))(endPosition);
            let charType = this._descriptors[testPosition].charType;
            if ((charType & charTypeFlags) === charType) return testPosition;
        }
        return MaskEngine.invalidIndex;
    }

    verifyEscapeChar(input: string, position: number) {
        return position >= 0 && position < this._text.length && this.testEscapeChar(input, position);
    }

    testEscapeChar(input: string, position: number) {
        let descriptor = this._descriptors[position];
        if (descriptor.isLiteralPosition) return this.skipLiterals && input === this._text[position];
        return this.resetOnPrompt && input === this.promptChar || this.resetOnSpace && input === MaskEngine.space;
    }

    testChar(input: string, position: number) {
        let resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (!MaskEngine.isPrintableChar(input)) {
                resultHint = 'invalidInput';
                return false;
            }
            let descriptor = this._descriptors[position];
            if (descriptor.isLiteralPosition) {
                if (this.skipLiterals && input === this._text[position]) {
                    resultHint = 'characterEscaped';
                    return true;
                }
                resultHint = 'nonEditPosition';
                return false;
            }
            if (input === this.promptChar) {
                if (this.resetOnPrompt) {
                    resultHint = descriptor.isAssigned ? 'sideEffect' : 'characterEscaped';
                    return true;
                }
                if (!this.allowPromptAsInput) {
                    resultHint = 'promptCharNotAllowed';
                    return false;
                }
            }
            if (input === MaskEngine.space && this.resetOnSpace) {
                resultHint = descriptor.isAssigned ? 'sideEffect' : 'characterEscaped';
                return true;
            }
            switch (this.mask[descriptor.maskPosition]) {
                case '#':
                    if (!(/^\p{Nd}$/u.test(input)) && input !== '-' && input !== '+' && input !== MaskEngine.space) {
                        resultHint = 'digitExpected';
                        return false;
                    }
                    break;
                case '0':
                    if (!(/^\p{Nd}$/u.test(input))) {
                        resultHint = 'digitExpected';
                        return false;
                    }
                    break;
                case '9':
                    if (!(/^\p{Nd}$/u.test(input)) && input !== MaskEngine.space) {
                        resultHint = 'digitExpected';
                        return false;
                    }
                    break;
                case 'L':
                    if (!(/^\p{L}$/u.test(input))) {
                        resultHint = 'letterExpected';
                        return false;
                    }
                    if (!/^[A-Za-z]$/.test(input) && this.asciiOnly) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
                case '?':
                    if (!(/^\p{L}$/u.test(input)) && input !== MaskEngine.space) {
                        resultHint = 'letterExpected';
                        return false;
                    }
                    if (!/^[A-Za-z]$/.test(input) && this.asciiOnly) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
                case '&':
                    if (!MaskEngine.isAscii(input) && this.asciiOnly) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
                case 'C':
                    if (!MaskEngine.isAscii(input) && this.asciiOnly && input !== MaskEngine.space) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
                case 'A':
                    if (!(/^[\p{L}\p{Nd}]$/u.test(input))) {
                        resultHint = 'alphanumericCharacterExpected';
                        return false;
                    }
                    if (!/^[0-9A-Za-z]$/.test(input) && this.asciiOnly) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
                case 'a':
                    if (!(/^[\p{L}\p{Nd}]$/u.test(input)) && input !== MaskEngine.space) {
                        resultHint = 'alphanumericCharacterExpected';
                        return false;
                    }
                    if (!/^[0-9A-Za-z]$/.test(input) && this.asciiOnly) {
                        resultHint = 'asciiCharacterExpected';
                        return false;
                    }
                    break;
            }
            resultHint = input === this._text[position] && descriptor.isAssigned ? 'noEffect' : 'success';
            return true;
        })();
        return { $: $r, resultHint };
    }

    testSetChar(input: string, position: number) {
        let resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (!($o => (resultHint = $o.resultHint, $o.$))(this.testChar(input, position))) return false;
            if (resultHint === 'success' || resultHint === 'sideEffect') this.setChar(input, position);
            return true;
        })();
        return { $: $r, resultHint };
    }

    testSetString(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            if (!($o => (testPosition = $o.testPosition, resultHint = $o.resultHint, $o.$))(this.testString(input, position))) return false;
            this.setString(input, position);
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    testString(input: string, position: number) {
        let testPosition: any, resultHint!: $MaskResultHintValue;
        const $r = (() => {
            resultHint = 'unknown';
            testPosition = position;
            if (input.length === 0) return true;
            for (const ch of input.split('')) {
                if (testPosition >= this._text.length) {
                    resultHint = 'unavailableEditPosition';
                    return false;
                }
                if (!this.testEscapeChar(ch, testPosition)) {
                    testPosition = this.findEditPositionFrom(testPosition, true);
                    if (testPosition === MaskEngine.invalidIndex) {
                        testPosition = this._text.length;
                        resultHint = 'unavailableEditPosition';
                        return false;
                    }
                }
                let tempHint!: $MaskResultHintValue; 
                if (!($o => (tempHint = $o.resultHint, $o.$))(this.testChar(ch, testPosition))) {
                    resultHint = tempHint;
                    return false;
                }
                if ((({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[tempHint] ?? tempHint) > (({ 'unknown': 0, 'characterEscaped': 1, 'noEffect': 2, 'sideEffect': 3, 'success': 4, 'asciiCharacterExpected': -1, 'alphanumericCharacterExpected': -2, 'digitExpected': -3, 'letterExpected': -4, 'signedDigitExpected': -5, 'invalidInput': -51, 'promptCharNotAllowed': -52, 'unavailableEditPosition': -53, 'nonEditPosition': -54, 'positionOutOfRange': -55 } as Record<string, number>)[resultHint] ?? resultHint)) resultHint = tempHint;
                testPosition = testPosition + 1 | 0;
            }
            testPosition = testPosition - 1 | 0;
            return true;
        })();
        return { $: $r, testPosition, resultHint };
    }

    setString(input: string, testPosition: number) {
        for (const ch of input.split('')) {
            if (!this.testEscapeChar(ch, testPosition)) testPosition = this.findEditPositionFrom(testPosition, true);
            this.setChar(ch, testPosition);
            testPosition = testPosition + 1 | 0;
        }
    }

    setChar(input: string, position: number) {
        let descriptor = this._descriptors[position];
        if (this.testEscapeChar(input, position)) {
            this.resetChar(position);
            return;
        }
        if ((/^\p{L}$/u.test(input))) {
            if ((/^\p{Lu}$/u.test(input))) {
                if (descriptor.caseConversion === 'toLower') input = $eq.text.toLower(input);
            } else if (descriptor.caseConversion === 'toUpper') {
                input = $eq.text.toUpper(input);
            }
        }
        $eq.collections.arraySet(this._text, position, input);
        if (!descriptor.isAssigned) {
            descriptor.isAssigned = true;
            this.assignedEditPositionCount = this.assignedEditPositionCount + 1 | 0;
            if (descriptor.charType === 2) this._requiredCharCount = this._requiredCharCount + 1 | 0;
        }
    }

    resetChar(position: number) {
        let descriptor = this._descriptors[position];
        if (!descriptor.isEditPosition || !descriptor.isAssigned) return;
        descriptor.isAssigned = false;
        $eq.collections.arraySet(this._text, position, this.promptChar);
        this.assignedEditPositionCount = this.assignedEditPositionCount - 1 | 0;
        if (descriptor.charType === 2) this._requiredCharCount = this._requiredCharCount - 1 | 0;
    }

    resetString(startPosition: number, endPosition: number) {
        startPosition = this.findAssignedEditPositionFrom(startPosition, true);
        if (startPosition === MaskEngine.invalidIndex) return;
        endPosition = this.findAssignedEditPositionFrom(endPosition, false);
        while (startPosition <= endPosition) {
            startPosition = this.findAssignedEditPositionFrom(startPosition, true);
            this.resetChar(startPosition);
            startPosition = startPosition + 1 | 0;
        }
    }

    toDisplayString() {
        if (!this.isPassword || this.assignedEditPositionCount === 0) return (this._text ?? []).join('');
        let text = $eq.text.stringBuilder(this._text.length);
        for (let position = 0; position < this._text.length; position = position + 1 | 0) {
            let descriptor = this._descriptors[position];
            text.append(descriptor.isEditPosition && descriptor.isAssigned ? this.passwordChar : this._text[position]);
        }
        return text.toString();
    }

    toString() {
        return this.toStringRange(true, this.includePrompt, this.includeLiterals, 0, this._text.length);
    }

    toStringWith(includePrompt: boolean, includeLiterals: boolean) {
        return this.toStringRange(true, includePrompt, includeLiterals, 0, this._text.length);
    }

    toStringRange(ignorePasswordChar: boolean, includePrompt: boolean, includeLiterals: boolean, startPosition: number, length: number) {
        if (length <= 0) return '';
        if (startPosition < 0) startPosition = 0;
        if (startPosition >= this._text.length) return '';
        let maxLength = this._text.length - startPosition | 0;
        if (length > maxLength) length = maxLength;
        if ((!this.isPassword || ignorePasswordChar) && includePrompt && includeLiterals) return $eq.text.chars(this._text, startPosition, length, 'value').join('');
        let text = $eq.text.stringBuilder();
        let lastPosition = (startPosition + length | 0) - 1 | 0;
        if (!includePrompt) {
            let lastLiteralPos = includeLiterals ? this.findNonEditPositionInRange(startPosition, lastPosition, false) : MaskEngine.invalidIndex;
            let lastAssignedPos = this.findAssignedEditPositionInRange(lastLiteralPos === MaskEngine.invalidIndex ? startPosition : lastLiteralPos, lastPosition, false);
            lastPosition = lastAssignedPos !== MaskEngine.invalidIndex ? lastAssignedPos : lastLiteralPos;
            if (lastPosition === MaskEngine.invalidIndex) return '';
        }
        for (let index = startPosition; index <= lastPosition; index = index + 1 | 0) {
            let descriptor = this._descriptors[index];
            if (descriptor.isEditPosition) {
                if (descriptor.isAssigned && this.isPassword && !ignorePasswordChar) text.append(this.passwordChar); else if (!descriptor.isAssigned && !includePrompt) text.append(MaskEngine.space); else text.append(this._text[index]);
            } else if (includeLiterals) {
                text.append(this._text[index]);
            }
        }
        return text.toString();
    }

    static isAscii(c: string) {
        return c >= '!' && c <= '~';
    }

    static isPrintableChar(c: string) {
        return (/^[\p{L}\p{Nd}]$/u.test(c)) || (/^\p{P}$/u.test(c)) || (/^\p{S}$/u.test(c)) || c === MaskEngine.space;
    }
}

